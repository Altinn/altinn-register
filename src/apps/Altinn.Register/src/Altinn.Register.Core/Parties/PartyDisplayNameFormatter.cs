using System.Buffers;
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Altinn.Register.Core.Parties;

/// <summary>
/// The kind of party a display name belongs to. Some formatting rules only
/// apply to one kind, e.g. legal entity suffixes for organizations.
/// </summary>
public enum PartyDisplayNameKind
{
    /// <summary>
    /// A person.
    /// </summary>
    Person,

    /// <summary>
    /// An organization.
    /// </summary>
    Organization,
}

/// <summary>
/// Formats party display names that are stored in all caps (as they come from
/// the National Population Register and the Central Coordinating Register)
/// into a less screaming form, e.g. <c>OSLO KOMMUNE</c> to <c>Oslo kommune</c>.
/// </summary>
/// <remarks>
/// Register is the authoritative place for how party names are displayed.
/// Frontends get the formatted name from register and do not need to format
/// it themselves.
/// <para>
/// Only the v2 API formats names. The v1 API returns names as they are stored,
/// on purpose: formatted names are one of the reasons for consumers to move to v2.
/// </para>
/// <para>
/// The rules started as a port of <c>formatDisplayName</c> in altinn-components,
/// <see href="https://github.com/Altinn/altinn-components/blob/main/lib/functions/name/name.ts"/>,
/// which frontends used before register formatted names. Change the rules here;
/// there is no need to keep them in step with that implementation.
/// </para>
/// <para>
/// The display name is formatted on the way out of register, and never stored,
/// so the rules can change without leaving stale data in the database.
/// </para>
/// </remarks>
public static partial class PartyDisplayNameFormatter
{
    /// <summary>
    /// Legal entity types that are written in uppercase when they are the last
    /// word of an organization name, e.g. <c>Test AS</c>.
    /// </summary>
    private static readonly FrozenSet<string> LegalEntityTypes = FrozenSet.Create(
        StringComparer.Ordinal,
        ["enk", "as", "da", "sa", "asa", "ba", "ans", "sti", "nuf", "se", "fkf", "kf", "ks", "iks", "gfs", "sf", "hf", "rhf"]);

    /// <summary>
    /// Common Norwegian nouns and conjunctions that stay lowercase after the
    /// first word of an organization name, e.g. <c>Oslo kommune</c> and
    /// <c>Møre og Romsdal fylkeskommune</c>.
    /// </summary>
    private static readonly FrozenSet<string> LowercaseWords = FrozenSet.Create(
        StringComparer.Ordinal,
        ["kommune", "fylkeskommune", "og"]);

    /// <summary>
    /// Nobiliary particles that stay lowercase in front of a name, e.g.
    /// <c>Otto von Bismarck</c> or <c>Maria dos Santos</c>.
    /// </summary>
    private static readonly FrozenSet<string> Particles = FrozenSet.Create(
        StringComparer.Ordinal,
        ["von", "dos"]);

    /// <summary>
    /// Particles that only stay lowercase as part of a compound particle in
    /// front of a name, e.g. <c>van der Berg</c> or <c>de la Cruz</c>. Van, De
    /// and Der are also given names (Vietnamese Văn, Chinese De, Armenian Der),
    /// so on their own they are capitalized.
    /// </summary>
    private static readonly FrozenSet<string> CompoundParticles = FrozenSet.Create(
        StringComparer.Ordinal,
        ["van", "de", "der", "den", "la", "las", "los"]);

    /// <summary>
    /// Vowels, including the Norwegian ones. Accented vowels are matched after
    /// decomposing them (NFD), so <c>é</c> counts as <c>e</c>. <c>Ø</c> does not
    /// decompose, so it is listed explicitly.
    /// </summary>
    private const string Vowels = "aeiouyæøåAEIOUYÆØÅ";

    private const char CapitalSigma = 'Σ';
    private const char FinalSigma = 'ς';

    /// <summary>
    /// Formats <paramref name="displayName"/> if, and only if, it is written in
    /// all caps (see <see cref="IsAllCaps(ReadOnlySpan{char})"/>). Names that are
    /// already cased are returned as they are.
    /// </summary>
    /// <param name="displayName">The display name, as stored in register.</param>
    /// <param name="kind">The kind of party the name belongs to.</param>
    /// <returns>The display name to show.</returns>
    [return: NotNullIfNotNull(nameof(displayName))]
    public static string? Normalize(string? displayName, PartyDisplayNameKind kind)
    {
        if (displayName is null || !IsAllCaps(displayName))
        {
            return displayName;
        }

        return FormatDisplayName(displayName, kind);
    }

    /// <summary>
    /// Gets whether <paramref name="value"/> is written in all caps: it has at
    /// least one uppercase letter, and no lowercase letters. Digits, punctuation
    /// and letters without case are ignored, so <c>TV 2 AS</c> is all caps.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is all caps.</returns>
    internal static bool IsAllCaps(ReadOnlySpan<char> value)
    {
        var hasUpper = false;

        foreach (var rune in value.EnumerateRunes())
        {
            if (Rune.IsLower(rune))
            {
                return false;
            }

            hasUpper |= Rune.IsUpper(rune);
        }

        return hasUpper;
    }

    /// <summary>
    /// Formats a display name by applying title casing, normalizing hyphenated
    /// words, and (for organizations) uppercasing known legal entity suffixes and
    /// acronyms.
    /// </summary>
    /// <remarks>
    /// This formats any input, also names that are already cased. It is internal
    /// so that code outside this class goes through
    /// <see cref="Normalize(string?, PartyDisplayNameKind)"/>, which only formats
    /// names that are in all caps. Tests call it directly to check the rules.
    /// </remarks>
    /// <param name="fullName">The full name of the person or organization.</param>
    /// <param name="kind">The kind of party the name belongs to.</param>
    /// <returns>The formatted display name.</returns>
    internal static string FormatDisplayName(string fullName, PartyDisplayNameKind kind)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return string.Empty;
        }

        var parts = fullName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        // A source that is already cased, e.g. "Ludwig van Beethoven", knows
        // better than us whether a word is a particle.
        var isCasedSource = !string.Equals(fullName, fullName.ToUpperInvariant(), StringComparison.Ordinal)
            && !string.Equals(fullName, fullName.ToLowerInvariant(), StringComparison.Ordinal);

        var words = new string[parts.Length];
        for (var idx = 0; idx < parts.Length; idx++)
        {
            words[idx] = FormatWord(parts, idx, kind, isCasedSource);
        }

        return string.Join(' ', words);
    }

    private static string FormatWord(string[] parts, int idx, PartyDisplayNameKind kind, bool isCasedSource)
    {
        var word = parts[idx];
        var isLastWord = idx == parts.Length - 1;
        var lowerWord = ToLower(word);
        var isOrganization = kind == PartyDisplayNameKind.Organization;

        if (isOrganization && isLastWord && LegalEntityTypes.Contains(lowerWord))
        {
            return lowerWord.ToUpperInvariant();
        }

        // Keep generic nouns/conjunctions lowercase, but never as the first word
        // (a name should always start with a capital letter).
        if (isOrganization && idx > 0 && LowercaseWords.Contains(lowerWord))
        {
            return lowerWord;
        }

        // Keep nobiliary particles lowercase when we know they are particles.
        if (IsLowercaseParticle(parts, idx, isCasedSource))
        {
            return lowerWord;
        }

        // Preserve initials and write them in uppercase, e.g. "J. K." or company
        // names like "A.B.C AS". Abbreviations of words, like "St.", are capitalized.
        if (IsInitials(word))
        {
            return word.ToUpperInvariant();
        }

        // Capitalize each part of words with a hyphen or a slash, e.g.
        // "Nordmann-Hansen", "SR-Bank" or "A/S".
        var builder = new StringBuilder(lowerWord.Length);
        var start = 0;
        for (var i = 0; i <= lowerWord.Length; i++)
        {
            if (i < lowerWord.Length && lowerWord[i] is not ('-' or '/'))
            {
                continue;
            }

            var part = lowerWord[start..i];
            builder.Append(IsAcronym(part, kind) ? part.ToUpperInvariant() : Capitalize(part));

            if (i < lowerWord.Length)
            {
                builder.Append(lowerWord[i]);
            }

            start = i + 1;
        }

        return builder.ToString();
    }

    /// <summary>
    /// Lowercases <paramref name="value"/> like JavaScript's <c>toLowerCase</c>
    /// does, which also applies the Unicode <c>Final_Sigma</c> rule: a capital
    /// sigma (Σ) at the end of a word becomes a final sigma (ς), not σ, e.g.
    /// <c>ΑΛΈΞΑΝΔΡΟΣ</c> becomes <c>αλέξανδρος</c>.
    /// <see cref="string.ToLowerInvariant()"/> only does simple case mapping,
    /// which always gives σ. Both keep the length of the string, so positions in
    /// <paramref name="value"/> are positions in the result.
    /// </summary>
    private static string ToLower(string value)
    {
        var lower = value.ToLowerInvariant();
        var index = value.IndexOf(CapitalSigma);
        if (index < 0)
        {
            return lower;
        }

        Span<char> chars = lower.Length <= 256 ? stackalloc char[lower.Length] : new char[lower.Length];
        lower.CopyTo(chars);

        for (; index >= 0; index = value.IndexOf(CapitalSigma, index + 1))
        {
            if (IsFinalSigma(value, index))
            {
                chars[index] = FinalSigma;
            }
        }

        return new string(chars);
    }

    /// <summary>
    /// The Unicode <c>Final_Sigma</c> condition: the sigma at <paramref name="index"/>
    /// is preceded by a cased letter, and not followed by one, ignoring
    /// case-ignorable characters (like accents and apostrophes) in between.
    /// See <see href="https://www.unicode.org/versions/latest/core-spec/chapter-3/#G54277"/>.
    /// </summary>
    private static bool IsFinalSigma(string value, int index)
    {
        var before = value.AsSpan(0, index);
        while (true)
        {
            if (Rune.DecodeLastFromUtf16(before, out var rune, out var consumed) != OperationStatus.Done)
            {
                return false;
            }

            if (IsCased(rune))
            {
                break;
            }

            if (!IsCaseIgnorable(rune))
            {
                return false;
            }

            before = before[..^consumed];
        }

        var after = value.AsSpan(index + 1);
        while (Rune.DecodeFromUtf16(after, out var rune, out var consumed) == OperationStatus.Done)
        {
            if (IsCased(rune))
            {
                return false;
            }

            if (!IsCaseIgnorable(rune))
            {
                break;
            }

            after = after[consumed..];
        }

        return true;
    }

    private static bool IsCased(Rune rune)
        => Rune.GetUnicodeCategory(rune) is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter;

    /// <summary>
    /// Case-ignorable characters, as Unicode defines them: marks, format
    /// characters, modifiers, and the characters that can appear inside a word,
    /// like apostrophes, periods and colons.
    /// </summary>
    private static bool IsCaseIgnorable(Rune rune)
        => Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format or UnicodeCategory.ModifierLetter or UnicodeCategory.ModifierSymbol
        || rune.Value is '\'' or '.' or ':' or '·' or '·' or '՟' or '״' or '‘' or '’' or '․' or '‧' or '︓' or '﹒' or '﹕' or '＇' or '．' or '：';

    private static bool IsParticle(string word)
    {
        var lowerWord = word.ToLowerInvariant();
        return Particles.Contains(lowerWord) || CompoundParticles.Contains(lowerWord);
    }

    private static bool IsLowercaseParticle(string[] parts, int idx, bool isCasedSource)
    {
        var word = parts[idx];

        // A name should always start with a capital letter.
        if (idx == 0 || !IsParticle(word))
        {
            return false;
        }

        var end = idx;
        while (end < parts.Length - 1 && IsParticle(parts[end + 1]))
        {
            end++;
        }

        // A particle is always followed by a name, so particles at the end of the
        // name are names, e.g. "Ola Van".
        if (end == parts.Length - 1)
        {
            return false;
        }

        if (isCasedSource)
        {
            return word[0] != char.ToUpperInvariant(word[0]);
        }

        var isCompound = end > idx || IsParticle(parts[idx - 1]);
        return isCompound || Particles.Contains(word.ToLowerInvariant());
    }

    /// <summary>
    /// Initials are words with periods where every segment is one letter, e.g.
    /// <c>J.</c> or <c>A.B.C</c>.
    /// </summary>
    private static bool IsInitials(string word)
    {
        if (!word.Contains('.'))
        {
            return false;
        }

        var segments = word.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > 0 && segments.All(static segment => segment.Length == 1);
    }

    /// <summary>
    /// Words without vowels are acronyms, e.g. "DNB", "TV 2" or "Oslo VVS". Only
    /// for organizations, since a person can have a name without vowels, e.g. "Ng".
    /// </summary>
    /// <remarks>
    /// Only Latin vowels count, so a Greek or Cyrillic word in an organization name
    /// would be kept in uppercase. This is a known limitation, not a bug to fix: in
    /// December 2026 no organization in register had a Greek or Cyrillic letter in
    /// its name (altinn-register#963). Add those vowels if that changes.
    /// </remarks>
    private static bool IsAcronym(string part, PartyDisplayNameKind kind)
        => kind == PartyDisplayNameKind.Organization
        && !part.Contains('.')
        && part.Normalize(NormalizationForm.FormD).AsSpan().IndexOfAny(Vowels) < 0;

    /// <summary>
    /// Capitalizes the first letter, and the letter after a one-letter prefix with
    /// an apostrophe or after Mc, e.g. "O'Brien", "L'Oréal" or "McDonald". "Mac" is
    /// left alone, since it also starts ordinary names like "Machado".
    /// </summary>
    private static string Capitalize(string part)
    {
        if (part.Length == 0)
        {
            return part;
        }

        var capitalized = string.Concat(char.ToUpperInvariant(part[0]).ToString(), part.AsSpan(1));
        return PrefixRegex().Replace(
            capitalized,
            static match => string.Concat(match.Groups["prefix"].Value, match.Groups["letter"].Value.ToUpperInvariant()),
            count: 1);
    }

    [GeneratedRegex(@"^(?<prefix>\p{L}['’]|Mc)(?<letter>\p{L})(?=\p{L})", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture)]
    private static partial Regex PrefixRegex();
}

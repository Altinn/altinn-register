using Altinn.Register.Core.Parties;

namespace Altinn.Register.Tests.UnitTests;

/// <summary>
/// Tests for <see cref="PartyDisplayNameFormatter"/>. Many of the cases in
/// <see cref="FormatDisplayName_Person"/> and <see cref="FormatDisplayName_Organization"/>
/// started as a port of <c>name.spec.ts</c> in altinn-components, from before
/// register formatted names.
/// </summary>
public class PartyDisplayNameFormatterTests
{
    private const PartyDisplayNameKind Person = PartyDisplayNameKind.Person;
    private const PartyDisplayNameKind Organization = PartyDisplayNameKind.Organization;

    [Theory]
    [InlineData("OLA NORDMANN")]
    [InlineData("TV 2 AS")]
    [InlineData("A.B.C AS")]
    [InlineData("BÆRUM KOMMUNE")]
    [InlineData("ØSTRE TOTEN")]
    [InlineData("ÅS KOMMUNE")]
    [InlineData("ŽELJKO ŠIMIĆ")]
    [InlineData("MÜLLER-LÜDENSCHEIDT")]
    [InlineData("ΑΛΈΞΑΝΔΡΟΣ")]
    [InlineData("ВЛАДИМИР")]
    [InlineData("ŽELJKO")] // Ž written as Z + combining caron
    [InlineData("A")]
    [InlineData("李 AS")]
    public void IsAllCaps_ReturnsTrue(string value)
    {
        PartyDisplayNameFormatter.IsAllCaps(value).ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123 456")]
    [InlineData("Ola Nordmann")]
    [InlineData("OLA NORDMANn")]
    [InlineData("Test AS")]
    [InlineData("BÆRUM KOMMUNe")]
    [InlineData("ŽELJKo")]
    [InlineData("æøå")]
    [InlineData("ž")]
    [InlineData("STRAßE")]
    [InlineData("李")]
    public void IsAllCaps_ReturnsFalse(string value)
    {
        PartyDisplayNameFormatter.IsAllCaps(value).ShouldBeFalse();
    }

    [Theory]
    [InlineData("TEST TESTESEN", "Test Testesen")]
    [InlineData("TEST TESTY-TEST", "Test Testy-Test")]
    [InlineData("  OLA   NORDMANN ", "Ola Nordmann")]
    [InlineData("TEST A.B.C", "Test A.B.C")]
    [InlineData("ola j. k. nordmann", "Ola J. K. Nordmann")]

    // Nobiliary particles
    [InlineData("URSULA VON DER LEYEN", "Ursula von der Leyen")]
    [InlineData("JOHANNES VAN DEN BERG", "Johannes van den Berg")]
    [InlineData("MARIA DE LA CRUZ", "Maria de la Cruz")]
    [InlineData("OTTO VON BISMARCK", "Otto von Bismarck")]
    [InlineData("MARIA DOS SANTOS", "Maria dos Santos")]
    [InlineData("NGUYEN VAN NAM", "Nguyen Van Nam")]
    [InlineData("LIU DE HUA", "Liu De Hua")]
    [InlineData("ARAM DER HOVANESSIAN", "Aram Der Hovanessian")]
    [InlineData("LUDWIG VAN BEETHOVEN", "Ludwig Van Beethoven")]
    [InlineData("Ola Van", "Ola Van")]
    [InlineData("ANNA VAN DER", "Anna Van Der")]
    [InlineData("DE GAULLE CHARLES", "De Gaulle Charles")]
    [InlineData("VAN DER BERG ANNA", "Van der Berg Anna")]
    [InlineData("Nguyen Van Nam", "Nguyen Van Nam")]
    [InlineData("Ludwig van Beethoven", "Ludwig van Beethoven")]

    // Apostrophes and prefixes
    [InlineData("CONAN O'BRIEN", "Conan O'Brien")]
    [InlineData("ANNA D'ANGELO", "Anna D'Angelo")]
    [InlineData("ANNA D’ANGELO", "Anna D’Angelo")]
    [InlineData("RONALD MCDONALD", "Ronald McDonald")]
    [InlineData("ALEXANDER MACDONALD", "Alexander Macdonald")]

    // Not organization rules
    [InlineData("WEI NG", "Wei Ng")]
    [InlineData("OLA KOMMUNE", "Ola Kommune")]
    [InlineData("KARI AS", "Kari As")]
    [InlineData("PER OG PÅL", "Per Og Pål")]

    // Non-English letters
    [InlineData("ÆRLIG ØSTBY ÅSHEIM", "Ærlig Østby Åsheim")]
    [InlineData("ŽELJKO ŠIMIĆ", "Željko Šimić")]
    [InlineData("MÜLLER-LÜDENSCHEIDT", "Müller-Lüdenscheidt")]
    [InlineData("JOSÉ ÁLVAREZ", "José Álvarez")]
    [InlineData("ĐORĐE ČOLIĆ", "Đorđe Čolić")]
    [InlineData("SÁMI ÁŠŠI ŊÁVVÁ", "Sámi Ášši Ŋávvá")]
    [InlineData("ВЛАДИМИР ПЕТРОВ", "Владимир Петров")]
    [InlineData("ŽELJKO", "Željko")]

    // Greek final sigma: Σ at the end of a word is ς, otherwise σ
    [InlineData("ΑΛΈΞΑΝΔΡΟΣ ΠΑΠΑΔΌΠΟΥΛΟΣ", "Αλέξανδρος Παπαδόπουλος")]
    [InlineData("ΟΔΥΣΣΕΑΣ", "Οδυσσεας")]
    [InlineData("ΣΑΣ", "Σας")]
    [InlineData("Σ", "Σ")]
    [InlineData("ΚΩΣ-ΤΑΣ", "Κως-Τας")]
    [InlineData("ΟΔΟΣ.", "Οδος.")]
    [InlineData("1Σ", "1σ")]
    [InlineData("ΑΣ́", "Ας́")] // a combining accent after the sigma is ignored
    [InlineData("ΑΣ́Α", "Ασ́α")]
    [InlineData("ΑΣ'ΤΑ", "Ασ'τα")] // an apostrophe inside a word is ignored

    // Turkish dotted capital I: İ is lowercased to i, except where it is capitalized again
    [InlineData("YİĞİT ÖZTÜRK", "Yiğit Öztürk")]
    [InlineData("İLKAY GÜNDOĞAN", "İlkay Gündoğan")]
    [InlineData("AYŞE-İPEK", "Ayşe-İpek")]
    [InlineData("YIGIT", "Yigit")]

    // Letters outside the Basic Multilingual Plane (surrogate pairs)
    [InlineData("𐐀𐐁", "𐐀𐐩")]
    public void FormatDisplayName_Person(string input, string expected)
    {
        PartyDisplayNameFormatter.FormatDisplayName(input, Person).ShouldBe(expected);
    }

    [Theory]
    [InlineData("test as", "Test AS")]
    [InlineData("WORK AS FRIENDS AS", "Work As Friends AS")]
    [InlineData("test testy-test da", "Test Testy-Test DA")]
    [InlineData("A.B.C AS", "A.B.C AS")]
    [InlineData("A.B.C X.Y.Z AS", "A.B.C X.Y.Z AS")]
    [InlineData("A.B.C consulting AS", "A.B.C Consulting AS")]
    [InlineData("acme corporation AS", "Acme Corporation AS")]
    [InlineData("A.B. services AS", "A.B. Services AS")]
    [InlineData("test.company AS", "Test.company AS")]

    // Legal entity suffixes
    [InlineData("TEST ENK", "Test ENK")]
    [InlineData("TEST ASA", "Test ASA")]
    [InlineData("TEST SA", "Test SA")]
    [InlineData("TEST BA", "Test BA")]
    [InlineData("TEST ANS", "Test ANS")]
    [InlineData("TEST NUF", "Test NUF")]
    [InlineData("TEST SE", "Test SE")]
    [InlineData("TEST FKF", "Test FKF")]
    [InlineData("TEST KF", "Test KF")]
    [InlineData("TEST KS", "Test KS")]
    [InlineData("TEST IKS", "Test IKS")]
    [InlineData("TEST GFS", "Test GFS")]
    [InlineData("TEST SF", "Test SF")]
    [InlineData("TEST HF", "Test HF")]
    [InlineData("TEST RHF", "Test RHF")]
    [InlineData("TEST STI", "Test STI")]
    [InlineData("AS TEST", "As Test")]

    // Particles in organization names
    [InlineData("NGUYEN VAN NAM FRISØR", "Nguyen Van Nam Frisør")]
    [InlineData("VAN DER LIPPE HOLDING AS", "Van der Lippe Holding AS")]

    // Apostrophes
    [InlineData("MCDONALD'S NORGE AS", "McDonald's Norge AS")]

    // Acronyms and abbreviations
    [InlineData("DNB BANK ASA", "DNB Bank ASA")]
    [InlineData("TV 2 AS", "TV 2 AS")]
    [InlineData("SR-BANK ASA", "SR-Bank ASA")]
    [InlineData("A/S NORSKE SHELL", "A/S Norske Shell")]
    [InlineData("ST. OLAVS HOSPITAL HF", "St. Olavs Hospital HF")]
    [InlineData("OSLO VVS AS", "Oslo VVS AS")]

    // Municipalities
    [InlineData("OSLO KOMMUNE", "Oslo kommune")]
    [InlineData("NORDRE LAND KOMMUNE", "Nordre Land kommune")]
    [InlineData("NORD-AURDAL KOMMUNE", "Nord-Aurdal kommune")]
    [InlineData("BÆRUM KOMMUNE", "Bærum kommune")]
    [InlineData("ÅS KOMMUNE", "Ås kommune")]
    [InlineData("TRØNDELAG FYLKESKOMMUNE", "Trøndelag fylkeskommune")]
    [InlineData("VIKEN FYLKESKOMMUNE", "Viken fylkeskommune")]
    [InlineData("MØRE OG ROMSDAL FYLKESKOMMUNE", "Møre og Romsdal fylkeskommune")]
    [InlineData("TROMS OG FINNMARK FYLKESKOMMUNE", "Troms og Finnmark fylkeskommune")]
    [InlineData("OSLO KOMMUNE UTDANNINGSETATEN", "Oslo kommune Utdanningsetaten")]
    [InlineData("KOMMUNE TEST AS", "Kommune Test AS")]
    [InlineData("OG TEST AS", "Og Test AS")]

    // Non-English letters
    [InlineData("ØSTRE TOTEN BYGG AS", "Østre Toten Bygg AS")]
    [InlineData("ÆRØ ÅLESUND DA", "Ærø Ålesund DA")]
    [InlineData("ŽIŽEK ČOKOLADA ENK", "Žižek Čokolada ENK")]
    [InlineData("MÜNCHENER RÜCK NUF", "Münchener Rück NUF")]
    [InlineData("CAFÉ ÉCLAIR AS", "Café Éclair AS")]
    [InlineData("ÉÉ AS", "Éé AS")]

    // Only words of ASCII consonants are acronyms. Any other letter, also a
    // consonant with a diacritic, means the word is formatted. This must hold
    // with and without ICU, so it does not depend on Unicode normalization.
    [InlineData("ŠŤ ČŘŽ AS", "Šť Čřž AS")]
    [InlineData("ΣΟΥΣΑΜΙ ΑΕ", "Σουσαμι Αε")]
    [InlineData("ВЛАДИМИР AS", "Владимир AS")]
    [InlineData("NRK VVS AS", "NRK VVS AS")]
    [InlineData("MÜLLER BYGG AS", "Müller Bygg AS")]
    [InlineData("BJÖRK DESIGN AS", "Björk Design AS")]
    [InlineData("SØR-TRØNDELAG RØR AS", "Sør-Trøndelag Rør AS")]
    [InlineData("HÛT ÂRT DA", "Hût Ârt DA")]
    [InlineData("ÉÉ AS", "Éé AS")] // é written as e + combining acute
    [InlineData("YİĞİT BYGG AS", "Yiğit Bygg AS")]
    public void FormatDisplayName_Organization(string input, string expected)
    {
        PartyDisplayNameFormatter.FormatDisplayName(input, Organization).ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FormatDisplayName_EmptyOrWhitespace_ReturnsEmpty(string input)
    {
        PartyDisplayNameFormatter.FormatDisplayName(input, Person).ShouldBe(string.Empty);
        PartyDisplayNameFormatter.FormatDisplayName(input, Organization).ShouldBe(string.Empty);
    }

    [Theory]
    [InlineData("OSLO KOMMUNE", Organization, "Oslo kommune")]
    [InlineData("DNB BANK ASA", Organization, "DNB Bank ASA")]
    [InlineData("ŽELJKO ŠIMIĆ", Person, "Željko Šimić")]
    [InlineData("URSULA VON DER LEYEN", Person, "Ursula von der Leyen")]
    public void Normalize_AllCaps_Formats(string input, PartyDisplayNameKind kind, string expected)
    {
        PartyDisplayNameFormatter.Normalize(input, kind).ShouldBe(expected);
    }

    [Theory]
    [InlineData("Oslo kommune", Organization)]
    [InlineData("test as", Organization)]
    [InlineData("Ludwig van Beethoven", Person)]
    [InlineData("ola nordmann", Person)]
    [InlineData("iPhone Reparasjon AS", Organization)]
    [InlineData("123456789", Organization)]
    [InlineData("", Person)]
    public void Normalize_NotAllCaps_ReturnsInputUnchanged(string input, PartyDisplayNameKind kind)
    {
        PartyDisplayNameFormatter.Normalize(input, kind).ShouldBeSameAs(input);
    }

    [Fact]
    public void Normalize_Null_ReturnsNull()
    {
        PartyDisplayNameFormatter.Normalize(null, Person).ShouldBeNull();
    }

    [Theory]
    [InlineData("OSLO KOMMUNE", Organization)]
    [InlineData("VAN DER LIPPE HOLDING AS", Organization)]
    [InlineData("MCDONALD'S NORGE AS", Organization)]
    [InlineData("URSULA VON DER LEYEN", Person)]
    [InlineData("CONAN O'BRIEN", Person)]
    [InlineData("ŽELJKO ŠIMIĆ", Person)]
    public void Normalize_IsIdempotent(string input, PartyDisplayNameKind kind)
    {
        var once = PartyDisplayNameFormatter.Normalize(input, kind);
        var twice = PartyDisplayNameFormatter.Normalize(once, kind);

        twice.ShouldBe(once);
    }
}

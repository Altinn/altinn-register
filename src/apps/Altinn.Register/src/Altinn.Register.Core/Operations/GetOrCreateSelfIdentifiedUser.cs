using Altinn.Authorization.ModelUtils;
using Altinn.Authorization.ProblemDetails;
using Altinn.Register.Contracts;
using Altinn.Register.Core.Errors;
using Altinn.Register.Core.Mediator;
using Altinn.Register.Core.Parties;
using Altinn.Register.Core.Parties.Records;
using Altinn.Register.Core.UnitOfWork;
using Altinn.Register.Core.Utils;
using Altinn.Urn;
using CommunityToolkit.Diagnostics;

namespace Altinn.Register.Core.Operations;

#pragma warning disable SA1649 // File name should match first type name

/// <summary>
/// Request to get an existing self-identified user, or create one if none exists.
/// </summary>
/// <remarks>
/// This is a union type representing either a <see cref="GetOrCreateSelfIdentifiedEmailUserRequest"/>,
/// or a <see cref="GetOrCreateSelfIdentifiedEduUserRequest"/>.
/// </remarks>
public readonly record struct GetOrCreateSelfIdentifiedUserRequest
    : IRequest<NewOrExisting<SelfIdentifiedUserRecord>>
{
    /// <summary>
    /// Creates a request to get or create a self-identified idporten-email user.
    /// </summary>
    /// <param name="email">The user email.</param>
    /// <returns>A request to get or create a self-identified idporten-email user.</returns>
    public static GetOrCreateSelfIdentifiedUserRequest Email(string email)
        => new(email: new GetOrCreateSelfIdentifiedEmailUserRequest(email));

    /// <summary>
    /// Creates a request to get or create a self-identified educational user.
    /// </summary>
    /// <param name="extRef">The external reference for the educational user.</param>
    /// <param name="username">The username for the educational user.</param>
    /// <returns>A request to get or create a self-identified educational user.</returns>
    public static GetOrCreateSelfIdentifiedUserRequest Educational(string extRef, string username)
        => new(eduUser: new GetOrCreateSelfIdentifiedEduUserRequest(extRef, username));

    private readonly SelfIdentifiedUserType _type;

    private readonly GetOrCreateSelfIdentifiedEmailUserRequest _emailUser;

    private readonly GetOrCreateSelfIdentifiedEduUserRequest _eduUser;

    /// <summary>
    /// Creates a new instance of <see cref="GetOrCreateSelfIdentifiedUserRequest"/> based on the provided email user request.
    /// </summary>
    /// <param name="email">The email user request.</param>
    internal GetOrCreateSelfIdentifiedUserRequest(GetOrCreateSelfIdentifiedEmailUserRequest email)
    {
        _type = SelfIdentifiedUserType.IdPortenEmail;
        _emailUser = email;
    }

    /// <summary>
    /// Creates a new instance of <see cref="GetOrCreateSelfIdentifiedUserRequest"/> based on the provided educational user request.
    /// </summary>
    /// <param name="eduUser">The educational user request.</param>
    internal GetOrCreateSelfIdentifiedUserRequest(GetOrCreateSelfIdentifiedEduUserRequest eduUser)
    {
        _type = SelfIdentifiedUserType.Educational;
        _eduUser = eduUser;
    }

    /// <summary>
    /// Implementation of the union type pattern.
    /// </summary>
    public object? Value => _type switch
    {
        SelfIdentifiedUserType.IdPortenEmail => _emailUser,
        SelfIdentifiedUserType.Educational => _eduUser,
        _ => null,
    };

    /// <summary>
    /// Indicates whether this request has a value (i.e. is a valid request).
    /// This will be <see langword="false"/> if the request was default-constructed or constructed with an unsupported type.
    /// </summary>
    public bool HasValue => _type switch
    {
        SelfIdentifiedUserType.IdPortenEmail => true,
        SelfIdentifiedUserType.Educational => true,
        _ => false,
    };

    /// <summary>
    /// Tries to get the email user request if this is an email user request.
    /// </summary>
    /// <param name="emailUser">The email user request if this is an email user request.</param>
    /// <returns><see langword="true"/> if this is an email user request, <see langword="false"/> otherwise.</returns>
    public bool TryGetValue(out GetOrCreateSelfIdentifiedEmailUserRequest emailUser)
    {
        if (_type == SelfIdentifiedUserType.IdPortenEmail)
        {
            emailUser = _emailUser;
            return true;
        }

        emailUser = default;
        return false;
    }

    /// <summary>
    /// Tries to get the educational user request if this is an educational user request.
    /// </summary>
    /// <param name="eduUser">The educational user request if this is an educational user request.</param>
    /// <returns><see langword="true"/> if this is an educational user request, <see langword="false"/> otherwise.</returns>
    public bool TryGetValue(out GetOrCreateSelfIdentifiedEduUserRequest eduUser)
    {
        if (_type == SelfIdentifiedUserType.Educational)
        {
            eduUser = _eduUser;
            return true;
        }

        eduUser = default;
        return false;
    }
}

/// <summary>
/// Request to get or create a self-identified user with an email (IdPorten) identity. The email is used as the unique identifier for the user.
/// </summary>
/// <param name="Email">The email of the user.</param>
public readonly record struct GetOrCreateSelfIdentifiedEmailUserRequest(string Email)
    : IRequest<NewOrExisting<SelfIdentifiedUserRecord>>;

/// <summary>
/// Request to get or create a self-identified educational user. The external reference is used as the unique identifier for the user.
/// </summary>
/// <param name="ExtRef">The external reference for the educational user.</param>
/// <param name="UserName">The username for the educational user (only used for creation if the user does not already exist).</param>
public readonly record struct GetOrCreateSelfIdentifiedEduUserRequest(string ExtRef, string UserName)
    : IRequest<NewOrExisting<SelfIdentifiedUserRecord>>;

/// <summary>
/// Get-or-create self-identified user in the register database.
/// </summary>
internal sealed class GetOrCreateSelfIdentifiedUserFromDBHandler(IUnitOfWorkManager manager)
    : IRequestHandler<GetOrCreateSelfIdentifiedUserRequest, NewOrExisting<SelfIdentifiedUserRecord>>
    , IRequestHandler<GetOrCreateSelfIdentifiedEmailUserRequest, NewOrExisting<SelfIdentifiedUserRecord>>
    , IRequestHandler<GetOrCreateSelfIdentifiedEduUserRequest, NewOrExisting<SelfIdentifiedUserRecord>>
{
    /// <inheritdoc/>
    public ValueTask<Result<NewOrExisting<SelfIdentifiedUserRecord>>> Handle(
        GetOrCreateSelfIdentifiedUserRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TryGetValue(out GetOrCreateSelfIdentifiedEmailUserRequest emailRequest))
        {
            return Handle(emailRequest, cancellationToken);
        }
        else if (request.TryGetValue(out GetOrCreateSelfIdentifiedEduUserRequest eduRequest))
        {
            return Handle(eduRequest, cancellationToken);
        }
        else
        {
            return ThrowHelper.ThrowArgumentException<ValueTask<Result<NewOrExisting<SelfIdentifiedUserRecord>>>>(
                "Request contained no value");
        }
    }

    /// <inheritdoc/>
    public async ValueTask<Result<NewOrExisting<SelfIdentifiedUserRecord>>> Handle(
        GetOrCreateSelfIdentifiedEmailUserRequest request,
        CancellationToken cancellationToken)
    {
        await using var uow = await manager.CreateAsync(
            activityName: "get or create email user",
            cancellationToken: cancellationToken);

        var parties = uow.GetPartyPersistence();
        var result = await parties.GetOrCreateSelfIdentifiedEmailUser(request.Email.ToLowerInvariant(), cancellationToken);
        if (result.IsProblem)
        {
            return result.Problem;
        }

        await uow.CommitAsync(cancellationToken);
        return result.Value;
    }

    /// <inheritdoc/>
    public async ValueTask<Result<NewOrExisting<SelfIdentifiedUserRecord>>> Handle(
        GetOrCreateSelfIdentifiedEduUserRequest request,
        CancellationToken cancellationToken)
    {
        await using var uow = await manager.CreateAsync(
            activityName: "get or create edu user",
            cancellationToken: cancellationToken);

        var parties = uow.GetPartyPersistence();
        var result = await parties.GetOrCreateSelfIdentifiedEduUser(
            request.ExtRef,
            request.UserName,
            cancellationToken);

        if (result.IsProblem)
        {
            return result.Problem;
        }

        await uow.CommitAsync(cancellationToken);
        return result.Value;
    }
}

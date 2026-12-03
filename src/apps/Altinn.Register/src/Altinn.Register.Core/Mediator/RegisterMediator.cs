using Altinn.Authorization.ProblemDetails;
using Altinn.Register.Core.Operations;
using Altinn.Register.Core.Parties;
using Altinn.Register.Core.Parties.Records;
using Microsoft.Extensions.DependencyInjection;

namespace Altinn.Register.Core.Mediator;

/// <summary>
/// A simple mediator implementation that dispatches request for register.
/// </summary>
internal sealed class RegisterMediator
{
    private ValueTask<Result<Contracts.V1.Organization>> Send(GetV1OrganizationRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1OrganizationRequest, Contracts.V1.Organization>
            .Handler<GetOrganizationFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<Contracts.V1.Party>> Send(GetV1PartyByIdRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1PartyByIdRequest, Contracts.V1.Party>
            .Handler<GetV1PartyByIdFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<Contracts.V1.Party>> Send(GetV1PartyByUuidRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1PartyByUuidRequest, Contracts.V1.Party>
            .Handler<GetV1PartyByUuidFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<IAsyncEnumerable<Contracts.V1.Party>>> Send(GetV1PartyListByIdRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1PartyListByIdRequest, IAsyncEnumerable<Contracts.V1.Party>>
            .Handler<GetV1PartyListByIdFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<IAsyncEnumerable<Contracts.V1.Party>>> Send(GetV1PartyListByUuidRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1PartyListByUuidRequest, IAsyncEnumerable<Contracts.V1.Party>>
            .Handler<GetV1PartyListByUuidFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<IAsyncEnumerable<Parties.PartyIdentifiers>>> Send(GetV1PartyIdentifiersRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1PartyIdentifiersRequest, IAsyncEnumerable<Parties.PartyIdentifiers>>
            .Handler<GetV1PartyIdentifiersFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<Contracts.V1.Person>> Send(GetV1PersonRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetV1PersonRequest, Contracts.V1.Person>
            .Handler<GetV1PersonFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<Contracts.V1.Party>> Send(LookupV1PartyRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<LookupV1PartyRequest, Contracts.V1.Party>
            .Handler<LookupV1PartyFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<Contracts.V1.PartyNamesLookupResult>> Send(LookupV1PartyNamesRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<LookupV1PartyNamesRequest, Contracts.V1.PartyNamesLookupResult>
            .Handler<LookupV1PartyNamesFromDBRequestHandler>(sender)
            .Handle(request, cancellationToken);

    private ValueTask<Result<NewOrExisting<SelfIdentifiedUserRecord>>> Send(GetOrCreateSelfIdentifiedUserRequest request, Sender sender, CancellationToken cancellationToken)
        => RequestDispatcher<GetOrCreateSelfIdentifiedUserRequest, NewOrExisting<SelfIdentifiedUserRecord>>
            .Handler<GetOrCreateSelfIdentifiedUserFromDBHandler>(sender)
            .Handle(request, cancellationToken);

    private static class RequestDispatcher<TRequest, TResponse>
        where TRequest : notnull, IRequest<TResponse>
        where TResponse : notnull
    {
        public static IRequestHandler<TRequest, TResponse> Handler<THandler>(Sender sender)
            where THandler : IRequestHandler<TRequest, TResponse>
            => sender.Services.GetRequiredService<THandler>();
    }

    /// <summary>
    /// Sender used by application. This is split from the mediator because the mediator is registered
    /// as a singleton, while the sender is registered as transient to allow it to use scoped services.
    /// </summary>
    internal sealed class Sender
        : IRequestSender<GetV1OrganizationRequest, Contracts.V1.Organization>
        , IRequestSender<GetV1PartyByIdRequest, Contracts.V1.Party>
        , IRequestSender<GetV1PartyByUuidRequest, Contracts.V1.Party>
        , IRequestSender<GetV1PartyListByIdRequest, IAsyncEnumerable<Contracts.V1.Party>>
        , IRequestSender<GetV1PartyListByUuidRequest, IAsyncEnumerable<Contracts.V1.Party>>
        , IRequestSender<GetV1PartyIdentifiersRequest, IAsyncEnumerable<Parties.PartyIdentifiers>>
        , IRequestSender<GetV1PersonRequest, Contracts.V1.Person>
        , IRequestSender<LookupV1PartyRequest, Contracts.V1.Party>
        , IRequestSender<LookupV1PartyNamesRequest, Contracts.V1.PartyNamesLookupResult>
        , IRequestSender<GetOrCreateSelfIdentifiedUserRequest, NewOrExisting<SelfIdentifiedUserRecord>>
    {
        private readonly RegisterMediator _mediator;
        private readonly IServiceProvider _services;

        /// <summary>
        /// Initializes a new instance of the <see cref="Sender"/> class.
        /// </summary>
        public Sender(RegisterMediator mediator, IServiceProvider services)
        {
            _mediator = mediator;
            _services = services;
        }

        /// <summary>
        /// Gets the <see cref="IServiceProvider"/>.
        /// </summary>
        internal IServiceProvider Services => _services;

        /// <inheritdoc/>
        public ValueTask<Result<Contracts.V1.Organization>> Send(
            GetV1OrganizationRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<Contracts.V1.Party>> Send(
            GetV1PartyByIdRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<Contracts.V1.Party>> Send(
            GetV1PartyByUuidRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<IAsyncEnumerable<Contracts.V1.Party>>> Send(
            GetV1PartyListByIdRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<IAsyncEnumerable<Contracts.V1.Party>>> Send(
            GetV1PartyListByUuidRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<IAsyncEnumerable<Parties.PartyIdentifiers>>> Send(
            GetV1PartyIdentifiersRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<Contracts.V1.Person>> Send(
            GetV1PersonRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<Contracts.V1.Party>> Send(
            LookupV1PartyRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<Contracts.V1.PartyNamesLookupResult>> Send(
            LookupV1PartyNamesRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);

        /// <inheritdoc/>
        public ValueTask<Result<NewOrExisting<SelfIdentifiedUserRecord>>> Send(
            GetOrCreateSelfIdentifiedUserRequest request,
            CancellationToken cancellationToken = default)
            => _mediator.Send(request, this, cancellationToken);
    }
}

using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.CustomerSessions;

/// <summary>True while the sign-in behind a customer token is live; checked on every customer request.</summary>
public sealed record ValidateCustomerSessionQuery(long PersonId, Guid Sid) : IRequest<bool>;

public sealed class ValidateCustomerSessionQueryHandler(ICustomerSessionStore store, TimeProvider timeProvider)
    : IRequestHandler<ValidateCustomerSessionQuery, bool>
{
    public Task<bool> Handle(ValidateCustomerSessionQuery request, CancellationToken ct)
        => request.PersonId <= 0 || request.Sid == Guid.Empty
            ? Task.FromResult(false)
            : store.IsValidAsync(request.PersonId, request.Sid, timeProvider.GetUtcNow().UtcDateTime, ct);
}

/// <summary>Ends the customer's own sign-in: the token stops working, also for someone who copied it.</summary>
public sealed record CustomerLogoutCommand : IRequest<Result>;

public sealed class CustomerLogoutCommandHandler(
    ICustomerSessionStore store, ICurrentUserService currentUser, TimeProvider timeProvider)
    : IRequestHandler<CustomerLogoutCommand, Result>
{
    public async Task<Result> Handle(CustomerLogoutCommand request, CancellationToken ct)
    {
        if (currentUser.SessionId is { } sid)
            await store.RevokeAsync(currentUser.UserId, sid, timeProvider.GetUtcNow().UtcDateTime, ct);
        return Result.Ok();
    }
}

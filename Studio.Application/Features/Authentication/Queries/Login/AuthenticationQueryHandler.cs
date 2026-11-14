using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(
    IStudioUnitOfWork uow,
    IPasswordHasher passwordHasher,
    ITokenIssuer tokenIssuer,
    ILogger<AuthenticationQueryHandler> logger)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    private const string InvalidCredentials = "نام کاربری یا کلمه عبور اشتباه است!";

    public async Task<Result<LoginUserDto>> Handle(LoginQuery request, CancellationToken cancellationToken)
    {
        var selectedRole = (byte)Domain.Enums.Roles.Unknown;
        if (!string.IsNullOrEmpty(request.SelectedRole))
        {
            if (!Enum.TryParse<Domain.Enums.Roles>(request.SelectedRole, ignoreCase: true, out var parsedRole))
                return Result<LoginUserDto>.Invalid("نقش انتخاب‌شده معتبر نیست!");
            selectedRole = (byte)parsedRole;
        }

        // Look up by user name only; the password is verified in memory against the stored hash.
        var user = string.IsNullOrEmpty(request.Username)
            ? null
            : await uow.Users
                .AsNoTracking()
                .Where(x => x.UserName == request.Username)
                .Select(x => new
                {
                    x.Id,
                    x.FirstName,
                    x.LastName,
                    x.Password,
                    x.Active,
                    Roles = x.UserRoles
                        .Where(y => y.Active && (selectedRole == 0 || y.RoleId == selectedRole))
                        .Select(r => new LoginUserRoleDto
                        {
                            Id = r.RoleId,
                            Title = r.Role.Title,
                            Name = r.Role.Name,
                            UserRoleId = r.Id
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

        // Always verify (dummy work for unknown users) so response time does not reveal whether the user exists.
        var verification = passwordHasher.Verify(user?.Password, request.Password);
        if (user is null || verification == PasswordVerificationOutcome.Failed)
            return Result<LoginUserDto>.Unauthorized(InvalidCredentials);

        if (!user.Active)
            return Result<LoginUserDto>.Forbidden("حساب کاربری شما غیرفعال شده!");

        if (user.Roles.Count == 0)
            return Result<LoginUserDto>.Forbidden("هیچ سمتی برای شما در سیستم تعریف نشده!");

        if (verification == PasswordVerificationOutcome.SuccessRehashNeeded)
            await UpgradePasswordHashAsync(user.Id, request.Password, cancellationToken);

        var loginUser = new LoginUserDto
        {
            Id = user.Id,
            UserName = request.Username,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = user.Roles
        };

        // API-01: a token is bound to exactly one role. With several roles the client shows a role selector and logs in
        // again with SelectedRole (the roles above are then narrowed to that one) — Login.aspx redirectPageByRole.
        if (loginUser.Roles.Count == 1)
            loginUser.Token = tokenIssuer.IssueToken(loginUser, loginUser.Roles[0]);

        return Result<LoginUserDto>.Ok(loginUser);
    }

    /// <summary>Replaces a legacy (plaintext / outdated) password value with a current hash. Never blocks login.</summary>
    private async Task UpgradePasswordHashAsync(long userId, string password, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await uow.Users.SingleAsync(x => x.Id == userId, cancellationToken);
            entity.Password = passwordHasher.Hash(password);

            var saved = await uow.SaveChangesAsync(cancellationToken);
            if (saved.IsFailure)
                logger.LogWarning("Upgrading the password hash for user {UserId} failed: {Reason}", userId, saved.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Upgrading the password hash for user {UserId} failed; it will be retried on next login.", userId);
        }
    }
}

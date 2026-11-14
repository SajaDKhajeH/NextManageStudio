using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Commands.ChangePassword;

public class ChangePasswordCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IPasswordHasher passwordHasher)
    : IRequestHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        var userId = currentUserService.UserId;
        var user = await uow.Users
                .Where(x => x.Id == userId)
                .SingleOrDefaultAsync(ct);

        if (user == null)
            return Result.NotFound("کاربری با این شناسه یافت نشد!");

        if (!user.Active)
            return Result.Forbidden("حساب کاربری شما غیرفعال است!");

        if (passwordHasher.Verify(user.Password, request.Password) != PasswordVerificationOutcome.Failed)
            return Result.Invalid("کلمه عبور جاری شما همین است!");

        user.Password = passwordHasher.Hash(request.Password);

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}

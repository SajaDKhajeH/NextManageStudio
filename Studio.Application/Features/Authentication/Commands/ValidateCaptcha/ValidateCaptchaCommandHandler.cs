namespace Studio.Application.Features.Authentication.Commands.ValidateCaptcha;

public class ValidateCaptchaCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<ValidateCaptchaCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ValidateCaptchaCommand request, CancellationToken ct)
    {
        var authKey = await uow.AuthKeys
            .Where(x => x.Id == request.CaptchaId)
            .FirstOrDefaultAsync(ct);

        if (authKey == null)
            return Result<bool>.Failed("کد تایید نامعتبر است");

        if (authKey.ExpirationTime < DateTime.Now)
            return Result<bool>.Failed("کد تایید منقضی شده است");

        if (authKey.Authenticated)
            return Result<bool>.Failed("کد تایید قبلاً استفاده شده است");

        if (authKey.Key != request.CaptchaCode)
            return Result<bool>.Failed("کد تایید را اشتباه وارد کرده‌اید");

        // Mark as authenticated
        authKey.Authenticated = true;
        authKey.AuthenticatedTime = DateTime.Now;
        
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result<bool>.Failed(result.Message);

        return Result<bool>.Ok(true);
    }
}

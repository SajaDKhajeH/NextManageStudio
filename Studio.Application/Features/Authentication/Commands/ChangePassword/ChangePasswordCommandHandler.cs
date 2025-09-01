using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Commands.ChangePassword
{
    public class ChangePasswordCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
        : IRequestHandler<ChangePasswordCommand, Result>
    {
        public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
        {
            var userId = currentUserService.UserId;
            var user = await uow.Users
                    .Where(x => x.Id == userId)
                    .SingleOrDefaultAsync(cancellationToken);

            if (user == null)
            {
                return Result.Failed("کاربری با این شناسه یافت نشد!");
            }
            if (!user.Active)
            {
                return Result.Failed("حساب کاربری شما غیرفعال است!");
            }
            if (request.Password == user.Password)
            {
                return Result.Failed("کلمه عبور جاری شما همین است!");
            }

            user.Password = request.Password;
            uow.Users.Update(user);

            var result = await uow.SaveChangesAsync(cancellationToken);
            if (!result.Success)
                return Result.Failed(result.Message);

            return Result.Ok();
        }
    }

}

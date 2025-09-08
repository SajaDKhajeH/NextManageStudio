using Studio.Domain.Repositories;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
public class CreatePaymentNotificationHandler(IStudioUnitOfWork uow, IShortUrlRepo shortUrlRepo)
: IRequestHandler<CreatePaymentNotificationCommand, Result>
{

    public async Task<Result> Handle(CreatePaymentNotificationCommand request, CancellationToken cancellationToken)
    {
        var url = await shortUrlRepo.GenerateUrlAsync(request, cancellationToken);
        return Result.Ok();
    }
}
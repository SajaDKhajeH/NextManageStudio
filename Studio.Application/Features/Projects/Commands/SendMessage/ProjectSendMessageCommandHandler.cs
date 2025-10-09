using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommandHandler(
    IStudioUnitOfWork uow,
    ISender mediator)
    : IRequestHandler<ProjectSendMessageCommand, Result<List<Result>>>
{
    public async Task<Result<List<Result>>> Handle(ProjectSendMessageCommand request, CancellationToken ct)
    {
        var projects = await uow.Projects
                .Where(x => request.ProjectIds.Contains(x.Id))
                .Select(x => new
                {
                    x.Id,
                    x.FamilyId,
                    x.StatusId,
                    DebitPrice = x.Family.Transactions.Sum(x => x.BedPrice - x.BesPrice)
                }).ToListAsync(ct);

        if (projects.Count != request.ProjectIds.Count())
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!");
        }
        if (request.ProjectStatusId > 0 && !projects.TrueForAll(x => x.StatusId == request.ProjectStatusId))
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!!!");
        }

        var results = new List<Result>();
        foreach (var project in projects)
        {
            var sms = new CreatePaymentNotificationCommand
            (
                project.FamilyId,
                InvoiceId: null,
                project.Id,
                request.SendToFather,
                request.SendToMother,
                project.DebitPrice,
                request.Message
            );
            results.Add(await mediator.Send(sms, ct));
        }

        if (results.Any(x => x.IsFailure))
            return Result<List<Result>>.Failed(string.Join(Environment.NewLine, results.Where(x => x.IsFailure).Select(x => x.Message)));

        return Result<List<Result>>.Ok(results);
    }
}

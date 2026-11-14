using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
using Studio.Domain.Repositories;

namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommandHandler(
    IStudioUnitOfWork uow,
    ISender mediator,
    ICurrentTenantService currentTenant,
    ISettingRepo settingRepo,
    Features.Projects.IProjectAccessService projectAccess)
    : IRequestHandler<ProjectSendMessageCommand, Result<List<Result>>>
{
    public async Task<Result<List<Result>>> Handle(ProjectSendMessageCommand request, CancellationToken ct)
    {
        // SEC-P04: project-type access (explicit deny, Admins unrestricted) — same rule for every project command.
        foreach (var projectId in (request.ProjectIds ?? []).Distinct())
        {
            var access = await projectAccess.CanAccessProjectAsync(projectId, ct);
            if (!access.Success)
                return access.Failed<List<Result>>();
        }

        var tenantId = currentTenant.CurrentTenant.TenantId;
        var hasSmsService = await settingRepo.HasSmsConfigAsync(tenantId, ct);
        if (!hasSmsService)
        {
            return Result<List<Result>>.Failed("سرویس پیامک برای شما فعال نیست");
        }

        var projects = await uow.Projects
            .Where(x => request.ProjectIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                x.FamilyId,
                x.StatusId,
                FamilyTitle = x.Family.Title,
                DebitPrice = x.Family.Transactions.Sum(y => y.BedPrice - y.BesPrice)
            }).ToListAsync(ct);

        if (projects.Count != request.ProjectIds.Count())
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!");
        }

        if (request.ProjectStatusId > 0 && !projects.TrueForAll(x => x.StatusId == request.ProjectStatusId))
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!!!");
        }

        if (projects.Any(x => x.DebitPrice <= 0))
        {
            if (projects.Count == 1)
            {
                return Result<List<Result>>.Failed("امکان ارسال پیامک بدهی برای این خانواده وجود ندارد(به علت عدم بدهی)");
            }
            else//more than one
            {
                string message = "امکان ارسال پیامک بدهی برای این خانواده ها وجود ندارد(به علت عدم بدهی)";
                message += Environment.NewLine;
                message += string.Join(Environment.NewLine, projects.Where(x => x.DebitPrice <= 0).Select(x => x.FamilyTitle));
                return Result<List<Result>>.Failed(message);
            }
        }

        var results = new List<Result>();
        foreach (var project in projects)
        {
            var sms = new CreatePaymentNotificationCommand
            (
                project.FamilyId,
                InvoiceId: null,
                project.Id,
                ScheduleId: null,
                request.SendToFather,
                request.SendToMother,
                project.DebitPrice,
                request.Message,
                ShortUrlPaymentType: Domain.Enums.ShortUrlPaymentTypes.ProjectDebit
            );
            results.Add(await mediator.Send(sms, ct));
        }

        if (results.Any(x => x.IsFailure))
            return Result<List<Result>>.Failed(string.Join(Environment.NewLine,
                results.Where(x => x.IsFailure).Select(x => x.Message)));

        return Result<List<Result>>.Ok(results);
    }
}
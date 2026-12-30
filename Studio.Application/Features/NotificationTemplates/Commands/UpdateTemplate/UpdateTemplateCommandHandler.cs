using Studio.Application.Features.Families.Occasions;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public class UpdateTemplateCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateTemplateCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateTemplateCommand request, CancellationToken ct)
    {
        var tmp = await uow.NotificationTemplates
            .Include(x => x.Users)
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(ct);

        if (tmp == null)
        {
            return Result<long>.Failed("Template not found.");
        }
        // Several steps can share one template; SaveStepSms gives each its own and knows the rules of a step.
        if (StepSmsRules.TemplateKeys.Contains(tmp.Key))
        {
            return Result<long>.Invalid("تنظیم پیامک مراحل آماده‌سازی تغییر کرده است. صفحه را یک بار تازه کنید.");
        }
        if (OccasionRules.AllowsLeadDays(tmp.Key) && !OccasionRules.IsValidLeadDays(request.SendDaysToEvent))
        {
            return Result<long>.Invalid($"تعداد روز باید بین ۰ تا {OccasionRules.MaxLeadDays.ToString().ToPersianNumber()} باشد.");
        }
        if (!string.IsNullOrEmpty(request.Title))
            tmp.Title = request.Title;
        tmp.TemplateText = request.NotificationTemplate;
        tmp.SendDaysToEvent = request.SendDaysToEvent;
        tmp.SendToFather = request.SendToFather;
        tmp.SendHoursToEvent = request.SendHoursToEvent;
        tmp.SendToMother = request.SendToMother;
        tmp.Active = request.Active;

        if (request.Users != null && request.Users.Any())
        {
            tmp.Users = uow.Users
                .Where(x => request.Users.Contains(x.Id))
                .Select(x => x)
                .ToList();
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            return Result<long>.Failed(result.Message);
        }
        return Result<long>.Ok(tmp.Id);
    }
}

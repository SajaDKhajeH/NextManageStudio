using Studio.Domain.Enums;

namespace Studio.Application.Constants;

public class NotificationScheduleConstants
{
    public static readonly string[] TemplateKeys =
        [
            NotificationTemplateKeys.ProjectBeneficiaryCreateProject,
            NotificationTemplateKeys.ProjectBeneficiaryReminder,
            .. Features.ProjectWorker.StepSms.StepSmsRules.TemplateKeys
        ];
}
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Loyalty;
using Studio.Application.Features.Surveys.Common;

namespace Studio.Application.Features.CustomerProfile;

/// <summary>
/// One section of the profile. Read-only: nothing is written, queued or sent. The data of a section is one family's, so
/// rows are projected flat (no per-row queries) and filtered/paged in memory by <see cref="CustomerProfileRules.Page"/>.
/// </summary>
public partial class GetCustomerProfileSectionQueryHandler(
    IStudioUnitOfWork uow, ICurrentTenantService tenant, ICustomerProfileAccess access, IAlertAccess alerts,
    ICustomerProfileReader reader) : IRequestHandler<GetCustomerProfileSectionQuery, Result<object>>
{
    private sealed record FamilyInfo(long Id, string Title, DateTime CreationTime, long? FatherId, long? MotherId);

    private FamilyInfo _family;
    private bool _loyalty;
    private bool _surveys;
    private AlertViewer _alertViewer;

    public async Task<Result<object>> Handle(GetCustomerProfileSectionQuery request, CancellationToken ct)
    {
        if (!await access.CanViewAsync(ct))
            return Result<object>.Forbidden("دسترسی به پرونده مشتری ندارید");
        if (!CustomerProfileRules.Sections.Contains(request.Section))
            return Result<object>.Invalid("بخش درخواستی معتبر نیست");

        _family = await uow.Families.AsNoTracking().Where(f => f.Id == request.FamilyId)
            .Select(f => new FamilyInfo(f.Id, f.Title, f.CreationTime, f.FatherId, f.MotherId))
            .FirstOrDefaultAsync(ct);
        if (_family == null)
            return Result<object>.NotFound(CustomerProfileRules.NotFoundMessage);

        _loyalty = await LoyaltyRules.IsEnabledAsync(uow, tenant.CurrentTenant.TenantId, ct);
        _surveys = await SurveyEnabledStore.IsEnabledAsync(uow, ct);
        _alertViewer = await alerts.GetViewerAsync(ct);
        if (!CustomerProfileRules.AllowedSections(_loyalty, _surveys, _alertViewer != null).Contains(request.Section))
            return Result<object>.Forbidden("این بخش برای شما فعال نیست");

        switch (request.Section)
        {
            case "overview": return Result<object>.Ok(await OverviewAsync(ct));
            case "family": return Result<object>.Ok(await FamilyAsync(ct));
            case "occasions":
                return Result<object>.Ok(new ProfileOccasions(_family.Id, Shamsi(Today), await OccasionsAsync(ct)));
            case "insights":
                if (request.PageIndex < 1 || request.PageSize < 1 || request.PageSize > CustomerProfileRules.MaxPageSize)
                    return Result<object>.Invalid("صفحه‌بندی نامعتبر است");
                return Result<object>.Ok(await InsightsAsync(request.PageIndex, request.PageSize, ct));
        }

        var section = request.Section switch
        {
            "appointments" => await AppointmentsAsync(ct),
            "projects" => await ProjectsAsync(ct),
            "production" => await ProductionAsync(ct),
            "finance" => await FinanceAsync(ct),
            "followups" => await FollowupsAsync(ct),
            "sms" => await SmsAsync(ct),
            "loyalty" => await LoyaltyAsync(ct),
            "surveys" => await SurveysAsync(ct),
            "alerts" => await AlertsAsync(ct),
            "documents" => await DocumentsAsync(ct),
            _ => await TimelineAsync(ct)
        };

        var (list, error) = CustomerProfileRules.Page(_family.Id, request.Section, section.Rows, section.Labels, section.Summary,
            request.PageIndex, request.PageSize, request.Q, request.Type, request.From, request.To);
        return error == null ? Result<object>.Ok(list) : Result<object>.Invalid(error);
    }
}

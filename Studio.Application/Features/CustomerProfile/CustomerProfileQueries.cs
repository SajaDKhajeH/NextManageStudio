using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Finance.Ledger;
using Studio.Application.Features.Loyalty;
using Studio.Application.Features.Surveys.Common;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerProfile;

using ProjectStatuses = Studio.Domain.Enums.ProjectStatuses;

/// <summary>Whether the user may open the customer's file, so that the pages know where a customer's name is a link.</summary>
public record GetCustomerProfileAccessQuery : IRequest<Result<bool>>;

public class GetCustomerProfileAccessQueryHandler(ICustomerProfileAccess access) : IRequestHandler<GetCustomerProfileAccessQuery, Result<bool>>
{
    public async Task<Result<bool>> Handle(GetCustomerProfileAccessQuery request, CancellationToken ct)
        => Result<bool>.Ok(await access.CanViewAsync(ct));
}

public record GetCustomerProfileQuery(long FamilyId) : IRequest<Result<ProfileHeaderDto>>;

public class GetCustomerProfileSectionQuery : IRequest<Result<object>>
{
    public long FamilyId { get; set; }
    public string Section { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string Q { get; set; }
    public string Type { get; set; }
    public string From { get; set; }
    public string To { get; set; }
}

public class GetCustomerProfileQueryHandler(
    IStudioUnitOfWork uow, ICurrentTenantService tenant, ICustomerProfileAccess access, IAlertAccess alerts)
    : IRequestHandler<GetCustomerProfileQuery, Result<ProfileHeaderDto>>
{
    public async Task<Result<ProfileHeaderDto>> Handle(GetCustomerProfileQuery request, CancellationToken ct)
    {
        if (!await access.CanViewAsync(ct))
            return Result<ProfileHeaderDto>.Forbidden("دسترسی به پرونده مشتری ندارید");

        var id = request.FamilyId;
        var family = await uow.Families.AsNoTracking().Where(f => f.Id == id)
            .Select(f => new { f.Id, f.Title, f.Active, f.CreationTime, f.DiscoveryMethodId })
            .FirstOrDefaultAsync(ct);
        if (family == null)
            return Result<ProfileHeaderDto>.NotFound(CustomerProfileRules.NotFoundMessage);

        var tenantId = tenant.CurrentTenant.TenantId;
        var ledger = await FamilyLedgerReader.LoadAsync(uow, id, ct, withProjects: false);
        var net = ledger.Net;
        var surveys = await SurveyEnabledStore.IsEnabledAsync(uow, ct);

        var projects = await uow.Projects.AsNoTracking().Where(p => p.FamilyId == id)
            .Select(p => new { p.IsFailed, p.Status.StepKey })
            .ToListAsync(ct);

        List<decimal> scores = surveys
            ? await (from a in uow.SurveyAnswers.AsNoTracking()
                     join p in uow.Projects.AsNoTracking() on a.ProjectId equals p.Id
                     where p.FamilyId == id && a.Score != null
                     select a.Score.Value).ToListAsync(ct)
            : [];

        return Result<ProfileHeaderDto>.Ok(new ProfileHeaderDto
        {
            FamilyId = family.Id,
            Code = family.Id.ToString(),
            Title = family.Title ?? "",
            Active = family.Active,
            RegisteredDate = family.CreationTime.ToShamsi(),
            AcquisitionSource = family.DiscoveryMethodId == null
                ? null
                : await uow.Items.AsNoTracking().Where(x => x.Id == family.DiscoveryMethodId).Select(x => x.Title).FirstOrDefaultAsync(ct),
            Tags = await uow.FamilyTags.AsNoTracking().Where(x => x.FamilyId == id && x.Tag != null)
                .OrderBy(x => x.Tag.Group.Priority).ThenBy(x => x.Tag.Priority).ThenBy(x => x.TagId)
                .Select(x => new ProfileTag(x.TagId, x.Tag.Title, x.Tag.Group.Title))
                .ToListAsync(ct),
            CurrencyUnit = CustomerBalanceRules.CurrencyLabel(await CustomerBalanceReader.IsTomanAsync(uow, tenantId, ct)),
            AllowedSections = CustomerProfileRules.AllowedSections(
                await LoyaltyRules.IsEnabledAsync(uow, tenantId, ct), surveys, await alerts.GetViewerAsync(ct) != null),
            // Booking, refund, follow-up and SMS stay off until their forms are connected (phase 2).
            Actions = new ProfileActions { BackToFamilies = true, Edit = true, Project = true, Debt = net > 0 },
            Summary = new ProfileSummary
            {
                NetSales = CustomerBalanceRules.Whole(ledger.TotalPayable),
                BalanceStatus = net > 0 ? "debtor" : net < 0 ? "creditor" : "settled",
                BalanceAmount = CustomerBalanceRules.Whole(Math.Abs(net)),
                RefundableAmount = net < 0 ? CustomerBalanceRules.Whole(Math.Min(ledger.UsableFreeCredit, -net)) : 0,
                ProjectCount = projects.Count(p => !p.IsFailed),
                OpenProjects = projects.Count(p => !p.IsFailed && p.StepKey != ProjectStatuses.SuccessFinished
                                                   && p.StepKey != ProjectStatuses.FailedFinished),
                Satisfaction = scores.Count == 0 ? null : Math.Round(scores.Average(), 1),
                SurveyCount = scores.Count
            }
        });
    }
}

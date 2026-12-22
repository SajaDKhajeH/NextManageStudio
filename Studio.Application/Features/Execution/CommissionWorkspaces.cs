namespace Studio.Application.Features.Execution;

// Phase 2 (commission rules, calculation, approval, settlement) is not implemented: the financial policy it needs has
// not been approved. These answer the pages with empty, clearly closed workspaces; nothing is calculated or posted.

public record CommissionPermissions(bool CanView = true, bool CanManage = false, bool CanPublish = false, bool CanApprove = false,
    bool CanSettle = false, bool FinancialPolicyReady = false, bool PercentageReady = false);

public record CommissionLookups(object[] Roles, object[] People, object[] ProjectTypes, object[] Branches, object[] Bases,
    object[] Triggers, object[] CashBanks, object[] PayTypes);

public record CommissionSummary(long ApprovedAmount = 0, long PaidAmount = 0, long PayableAmount = 0, int PersonnelCount = 0);

public record CommissionWorkspaceDto(object[] Items, int TotalCount, CommissionLookups Lookups, CommissionPermissions Permissions,
    CommissionSummary Summary, string Currency)
{
    public static CommissionWorkspaceDto Closed()
        => new([], 0, new CommissionLookups([], [], [], [], [], [], [], []), new CommissionPermissions(), new CommissionSummary(), "");
}

public static class CommissionPhase
{
    public const string NotReadyMessage = "محاسبه و تسویه پورسانت هنوز فعال نشده است؛ ابتدا سیاست مالی باید تأیید شود.";
}

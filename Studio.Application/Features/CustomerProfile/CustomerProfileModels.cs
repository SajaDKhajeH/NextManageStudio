namespace Studio.Application.Features.CustomerProfile;

// Wire contract of CustomerProfile.aspx (new-feature/Mahya_CustomerProfile_V2_Claude_EN.md). Property names are fixed by the page.

public record ProfileTag(long Id, string Title, string GroupTitle);

public record ProfileField(string Label, string Value);

public class ProfileActions
{
    public bool BackToFamilies { get; set; }
    public bool Edit { get; set; }
    public bool Booking { get; set; }
    public bool Project { get; set; }
    public bool Debt { get; set; }
    public bool Refund { get; set; }
    public bool Followup { get; set; }
    public bool Sms { get; set; }
}

public class ProfileSummary
{
    public long NetSales { get; set; }
    /// <summary><c>debtor</c> | <c>creditor</c> | <c>settled</c>.</summary>
    public string BalanceStatus { get; set; }
    public long BalanceAmount { get; set; }
    public long RefundableAmount { get; set; }
    public int ProjectCount { get; set; }
    public int OpenProjects { get; set; }
    public decimal? Satisfaction { get; set; }
    public int SurveyCount { get; set; }
}

public class ProfileHeaderDto
{
    public long FamilyId { get; set; }
    public string Code { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public string RegisteredDate { get; set; }
    public string AcquisitionSource { get; set; }
    public List<ProfileTag> Tags { get; set; } = [];
    public string CurrencyUnit { get; set; }
    public List<string> AllowedSections { get; set; } = [];
    public ProfileActions Actions { get; set; }
    public ProfileSummary Summary { get; set; }
}

public abstract record ProfileSection(long FamilyId, string Section);

public record ProfileRelation(long FamilyId, string Title, bool CanViewCustomerProfile);

public class ProfileOccasion
{
    public string Title { get; set; }
    public string PersonLabel { get; set; }
    public string OriginalDate { get; set; }
    public string NextDate { get; set; }
    public int DaysUntil { get; set; }
}

public record ProfileEvent(string Section, string Title, string Date, string Description);

public record ProfileCustomerInsights(ProfileRelation Referrer, int? ReferralTotalCount);

public record ProfileOverview(long FamilyId) : ProfileSection(FamilyId, "overview")
{
    public List<ProfileField> Contacts { get; init; }
    public List<ProfileEvent> NextActions { get; init; }
    public List<ProfileEvent> RecentEvents { get; init; }
    public List<ProfileEvent> Insights { get; init; }
    public ProfileCustomerInsights CustomerInsights { get; init; }
    public List<ProfileOccasion> UpcomingOccasions { get; init; }
}

public record ProfileGroup(string Title, List<ProfileField> Fields);

public record ProfileFamily(long FamilyId, List<ProfileGroup> Groups) : ProfileSection(FamilyId, "family");

public record ProfileOccasions(long FamilyId, string AsOfDate, List<ProfileOccasion> Items) : ProfileSection(FamilyId, "occasions");

public record ProfileReferral(long FamilyId, string Title, string Date, string Status, string StatusTone, bool CanViewCustomerProfile);

public record ProfileService(string Title, int ProjectCount);

public record ProfileInsights(long FamilyId) : ProfileSection(FamilyId, "insights")
{
    public ProfileRelation Referrer { get; init; }
    public List<ProfileReferral> Referrals { get; init; }
    public int ReferralTotalCount { get; init; }
    public List<ProfileField> Preferences { get; init; }
    public List<ProfileField> ActivitySummary { get; init; }
    public List<ProfileService> Services { get; init; }
    public List<ProfileField> SatisfactionSummary { get; init; }
    public List<ProfileField> ComplaintSummary { get; init; }
}

public record ProfileOption(string Value, string Label);

/// <summary>One row of a list section; a section fills only its own columns (absent ones are shown as «—»).</summary>
public class ProfileRow
{
    public string Title { get; set; }
    public string Date { get; set; }
    /// <summary>Jalali <c>yyyy/MM/dd</c> the date filter compares.</summary>
    public string DateKey { get; set; }
    public string Type { get; set; }
    /// <summary>Stable key of the «نوع / وضعیت» filter.</summary>
    public string FilterType { get; set; }
    public string Status { get; set; }
    public string StatusTone { get; set; }
    public string Location { get; set; }
    public string Staff { get; set; }
    public string Amount { get; set; }
    public string Balance { get; set; }
    public string Sessions { get; set; }
    public string Due { get; set; }
    public string Stage { get; set; }
    public string Entered { get; set; }
    public string Recipient { get; set; }
    public string Score { get; set; }
    public string Project { get; set; }
    public List<ProfileField> Details { get; set; }
    public string Target { get; set; }
    public long? ProjectId { get; set; }
    public bool CanOpen { get; set; }

    public ProfileRow OpenProject(long? projectId)
    {
        if (projectId is > 0)
        {
            Target = "project";
            ProjectId = projectId;
            CanOpen = true;
        }
        return this;
    }
}

public record ProfileList(long FamilyId, string Section, List<ProfileRow> Rows, int TotalCount, List<ProfileOption> TypeOptions,
    List<ProfileField> Summary) : ProfileSection(FamilyId, Section);

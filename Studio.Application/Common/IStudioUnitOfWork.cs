using Microsoft.EntityFrameworkCore.Storage;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Entities.Tags;

namespace Studio.Application.Common;

public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken);
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="operation"/> in one database transaction: committed when it returns a successful
    /// <see cref="Result"/>, rolled back when it returns a failure or throws. Nested calls join the outer transaction.
    /// Dispatch domain events only after this method returns successfully.
    /// </summary>
    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken) where TResult : Result;

    /// <summary>
    /// Acquires an exclusive, named application lock held until the current transaction ends. Serializes
    /// check-then-act sequences (e.g. "is this time slot free? then book it") across concurrent requests.
    /// Requires an active transaction (<see cref="ExecuteInTransactionAsync{TResult}"/> / <see cref="BeginTransactionAsync"/>).
    /// </summary>
    public Task AcquireExclusiveLockAsync(string resource, CancellationToken cancellationToken);
}

public interface IStudioUnitOfWork : IUnitOfWork
{
    public void UseTenant(int tenantId);
    /// <summary>Forgets every tracked, unsaved change (after a failed save in a batch worker).</summary>
    public void DiscardPendingChanges();
    public DbSet<Tenant> Tenants { get; }
    public DbSet<TenantFeature> TenantFeatures { get; }
    public DbSet<SiteProfile> SiteProfiles { get; }
    public DbSet<BookingOtp> BookingOtps { get; }
    public DbSet<BookingReceipt> BookingReceipts { get; }
    public DbSet<SiteSmsOutbox> SiteSmsOutbox { get; }
    public DbSet<BookingRequest> BookingRequests { get; }
    public DbSet<SiteLead> SiteLeads { get; }
    public DbSet<BookingPattern> BookingPatterns { get; }
    public DbSet<SiteTopic> SiteTopics { get; }
    public DbSet<BankAccountProfile> BankAccountProfiles { get; }
    public DbSet<BankAccountChange> BankAccountChanges { get; }
    public DbSet<LocationProfile> LocationProfiles { get; }
    public DbSet<HallTopic> HallTopics { get; }
    public DbSet<SiteMedia> SiteMedias { get; }
    public DbSet<User> Users { get; }
    public DbSet<Item> Items { get; }
    public DbSet<Category> Categories { get; }
    public DbSet<Role> Roles { get; }
    public DbSet<UserRole> UserRoles { get; }
    public DbSet<Person> Persons { get; }
    public DbSet<Family> Families { get; }
    public DbSet<Child> Children { get; }
    public DbSet<Invoice> Invoices { get; }
    public DbSet<InvoiceDetail> InvoiceDetails { get; }
    public DbSet<InvoiceChange> InvoiceChanges { get; }
    public DbSet<Product> Products { get; }
    public DbSet<Permission> Permissions { get; }
    public DbSet<DataPermission> DataPermissions { get; }
    public DbSet<Page> Pages { get; }
    public DbSet<Setting> Settings { get; }
    public DbSet<Holiday> Holidays { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractTemplate> ContractTemplates { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractTemplateProjectType> ContractTemplateProjectTypes { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractTemplateVersion> ContractTemplateVersions { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractTemplateField> ContractTemplateFields { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractManualValue> ContractManualValues { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractPrintLog> ContractPrintLogs { get; }
    public DbSet<Studio.Domain.Entities.Contracts.ContractAnalysisSession> ContractAnalysisSessions { get; }
    public DbSet<Studio.Domain.Entities.Invoices.InvoiceTemplate> InvoiceTemplates { get; }
    public DbSet<Notification> Notifications { get; }
    public DbSet<NotificationSchedule> NotificationSchedules { get; }
    public DbSet<NotificationTemplate> NotificationTemplates { get; }
    public DbSet<ProjectTypeNotificationTemplate> ProjectTypeNotificationTemplates { get; }
    public DbSet<Cost> Costs { get; }
    public DbSet<Transaction> Transactions { get; }
    public DbSet<Domain.Entities.Cheques.Cheque> Cheques { get; }
    public DbSet<Domain.Entities.Cheques.ChequeHistory> ChequeHistories { get; }
    public DbSet<OnlinePayment> OnlinePayments { get; }
    /// <summary>Finance V3: which invoice (or refund) each payment pays for.</summary>
    public DbSet<PaymentAllocation> PaymentAllocations { get; }
    public DbSet<FinancialAuditLog> FinancialAuditLogs { get; }
    public DbSet<CustomerBalanceOperation> CustomerBalanceOperations { get; }
    public DbSet<ShortUrl> ShortUrls { get; }
    public DbSet<Schedule> Schedules { get; }
    public DbSet<Domain.Entities.File> Files { get; }
    public DbSet<Project> Projects { get; }
    public DbSet<ProjectTime> ProjectTimes { get; }
    public DbSet<ProjectProjectType> ProjectProjectTypes { get; }
    public DbSet<ProjectLog> ProjectLogs { get; }
    public DbSet<ProjectDesc> ProjectDescs { get; }
    //public DbSet<ProjectStaff> ProjectStaffs { get; }
    public DbSet<ProjectPhoto> ProjectPhotos { get; }
    public DbSet<ProjectVideo> ProjectVideos { get; }
    public DbSet<ProjectAlbum> ProjectAlbums { get; }
    //public DbSet<ProjectEquipment> ProjectEquipments { get; }
    public DbSet<ProjectStatus> ProjectStatuses { get; }
    public DbSet<ProjectCheckListItem> ProjectCheckListItems { get; }
    public DbSet<ProjectAcceptedRule> ProjectAcceptedRules { get; }
    public DbSet<ViewFamily> ViewFamilies { get; }
    public DbSet<TagGroup> TagGroups { get; }
    public DbSet<SurveyTemplate> SurveyTemplates { get; }
    public DbSet<SurveyTemplateVersion> SurveyTemplateVersions { get; }
    public DbSet<SurveyRule> SurveyRules { get; }
    public DbSet<SurveyRuleProjectType> SurveyRuleProjectTypes { get; }
    public DbSet<SurveyInvitation> SurveyInvitations { get; }
    public DbSet<SurveyAnswer> SurveyAnswers { get; }
    public DbSet<SurveyFollowup> SurveyFollowups { get; }
    public DbSet<SurveySetting> SurveySettings { get; }
    public DbSet<Domain.Entities.Execution.ExecutionRole> ExecutionRoles { get; }
    public DbSet<Domain.Entities.Execution.ExecutionRoleEligibility> ExecutionRoleEligibilities { get; }
    public DbSet<Domain.Entities.Execution.ExecutionAssignment> ExecutionAssignments { get; }
    public DbSet<Domain.Entities.Execution.ExecutionActivity> ExecutionActivities { get; }
    public DbSet<Domain.Entities.Execution.ExecutionActivityPerformer> ExecutionActivityPerformers { get; }
    public DbSet<Domain.Entities.Execution.ExecutionActivityEvent> ExecutionActivityEvents { get; }
    public DbSet<Domain.Entities.Execution.ExecutionStatusMapping> ExecutionStatusMappings { get; }
    public DbSet<Tag> Tags { get; }
    public DbSet<FamilyTag> FamilyTags { get; }
    public DbSet<ProjectTag> ProjectTags { get; }
    public DbSet<AuthKey> AuthKeys { get; }
    public DbSet<OTPRateLimit> OTPRateLimits { get; }
    public DbSet<CustomerFileReaction> CustomerFileReactions { get; }
    public DbSet<LoginAuditLog> LoginAuditLogs { get; }
    public DbSet<StudioWorkDay> StudioWorkDays { get; }
    public DbSet<TrackDetail> TrackDetails { get; }
    public DbSet<Track> Tracks { get; }
    public DbSet<Domain.Entities.Loyalty.LoyaltyAccount> LoyaltyAccounts { get; }
    public DbSet<Domain.Entities.Loyalty.LoyaltyLedgerEntry> LoyaltyLedgerEntries { get; }
    public DbSet<Domain.Entities.Loyalty.LoyaltyReferral> LoyaltyReferrals { get; }
    public DbSet<Domain.Entities.Loyalty.LoyaltyCampaign> LoyaltyCampaigns { get; }
    public DbSet<Domain.Entities.Loyalty.LoyaltySettings> LoyaltySettings { get; }
    public DbSet<Domain.Entities.ReleaseNotes.ReleaseNote> ReleaseNotes { get; }
    public DbSet<Domain.Entities.ReleaseNotes.ReleaseNoteItem> ReleaseNoteItems { get; }
    public DbSet<Domain.Entities.Help.HelpPage> HelpPages { get; }
    public DbSet<Domain.Entities.Help.HelpPageVersion> HelpPageVersions { get; }
    public DbSet<Domain.Entities.Help.HelpImage> HelpImages { get; }
    public DbSet<Domain.Entities.Help.FaqCategory> FaqCategories { get; }
    public DbSet<Domain.Entities.Help.FaqItem> FaqItems { get; }



    public void ChangeValues<T>(T entry, T newValues);
}

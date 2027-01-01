using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Entities.Tags;

namespace Studio.Infrastructure.Persistence;

public partial class StudioDbContext
{
    /// <summary>
    /// Tenant + soft-delete global query filters.
    /// <para>
    /// Every filter references the <see cref="CurrentTenantId"/> <b>instance member</b> of this context. EF Core turns that
    /// into a query parameter evaluated against the context executing the query, so a single shared model serves all
    /// tenants and each query always uses the tenant of its own context (CRIT-01 / MAJ-04). Do not replace
    /// <see cref="CurrentTenantId"/> with a local variable or a method argument: that would be captured as a constant at
    /// model-build time and leak data across tenants.
    /// </para>
    /// </summary>
    private void ApplyGlobalQueryFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<UserRole>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Family>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Child>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Invoice>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<InvoiceDetail>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Product>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Item>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Cost>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Transaction>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Cheques.Cheque>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Cheques.ChequeHistory>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // append-only audit
        modelBuilder.Entity<PaymentAllocation>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false); // Finance V3
        modelBuilder.Entity<FinancialAuditLog>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // Finance V3, append-only audit
        modelBuilder.Entity<CustomerBalanceOperation>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Schedule>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.File>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);

        modelBuilder.Entity<Project>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectTime>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectStatus>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectLog>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProjectReturn>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProjectCorrection>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProjectAcceptedRule>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectCheckListItem>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // SEC-D02 (no soft delete)
        // SEC-DB01: background jobs run with CurrentTenantId = 0 — they must use UseTenant(id) or
        // IgnoreQueryFilters() + an explicit TenantId predicate (see BirthdaySmsSenderWorker, OtpChallengeStore).
        modelBuilder.Entity<Notification>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<CustomerFileReaction>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectStaff>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectAlbum>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectPhoto>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectVideo>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectEquipment>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);

        // Execution responsibilities (no soft delete: roles are deactivated, activities are history).
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionRole>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionRoleEligibility>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionAssignment>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionActivity>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionActivityPerformer>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionActivityEvent>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Execution.ExecutionStatusMapping>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

        modelBuilder.Entity<Domain.Entities.Contracts.ContractTemplate>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Contracts.ContractTemplateProjectType>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Contracts.ContractTemplateVersion>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Contracts.ContractTemplateField>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Contracts.ContractManualValue>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Contracts.ContractPrintLog>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Contracts.ContractAnalysisSession>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Invoices.InvoiceTemplate>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Holiday>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Setting>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<MoneyUnitChange>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

        modelBuilder.Entity<DataPermission>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Permission>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // SEC-A04 (no soft delete)
        modelBuilder.Entity<OnlinePayment>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // SEC-D03 (no soft delete)
        // DOM-01: remaining tenant-owned types (no soft delete on any of them).
        modelBuilder.Entity<AuthKey>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<OTPRateLimit>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<LoginThrottle>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<UserSession>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // AUTH 1
        modelBuilder.Entity<CustomerSession>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // customer panel
        modelBuilder.Entity<TenantStorage>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // host of the project photos
        modelBuilder.Entity<ProjectPhotoFile>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ImpersonationGrant>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Support.SupportTicket>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Support.SupportTicketAttachment>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Support.SupportTicketOutbox>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Support.SupportTicketMessage>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<LoginTicket>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<UserTwoFactor>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // AUTH 2
        modelBuilder.Entity<UserRecoveryCode>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<TrustedDevice>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<LoginAuditLog>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // append-only audit
        modelBuilder.Entity<Setting>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ShortUrl>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<InvoiceChange>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProjectDesc>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProjectProjectType>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<StudioWorkShift>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<StudioWorkShiftStaff>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

        modelBuilder.Entity<NotificationTemplate>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false); // DOM-01: + soft delete
        modelBuilder.Entity<ProjectTypeNotificationTemplate>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<NotificationSchedule>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<ViewFamily>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        // Staff pay (removed rows stay as history; the store leaves them out).
        modelBuilder.Entity<Domain.Entities.StaffPay.StaffPaySettings>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.StaffPay.StaffPaySalaryRole>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.StaffPay.StaffPayRule>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.StaffPay.StaffPaySalary>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.StaffPay.StaffPayManualAmount>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        // Alert Center V2 (tenant-owned, no soft delete; history is append-only).
        modelBuilder.Entity<AlertSettings>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<AlertRule>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<AlertRuleScope>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Alert>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<AlertUserState>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<AlertEvent>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<AlertOutbox>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProductionTransition>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Flows.Flow>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Flows.FlowAction>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Flows.FlowEvent>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Flows.FlowRun>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.StaffWork.StaffEdit>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.StaffWork.StaffEditField>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

        modelBuilder.Entity<TagGroup>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyTemplate>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyTemplateVersion>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyRule>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyInvitation>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyAnswer>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyFollowup>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveyRuleProjectType>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Surveys.SurveySetting>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.HallTopic>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.LocationProfile>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.BankAccountProfile>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.BankAccountChange>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.SiteTopic>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.SiteMedia>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.BookingPattern>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.SiteProfile>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.BookingRequest>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.SiteLead>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.BookingReceipt>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.SiteSmsOutbox>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.BookingOtp>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.TenantFeature>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Tag>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<FamilyTag>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProjectTag>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

        modelBuilder.Entity<StudioWorkDay>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

        modelBuilder.Entity<Track>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<TrackDetail>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);

        modelBuilder.Entity<Domain.Entities.Loyalty.LoyaltyAccount>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Loyalty.LoyaltyLedgerEntry>().HasQueryFilter(x => x.TenantId == CurrentTenantId); // append-only
        modelBuilder.Entity<Domain.Entities.Loyalty.LoyaltyReferral>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Domain.Entities.Loyalty.LoyaltyCampaign>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.Loyalty.LoyaltySettings>().HasQueryFilter(x => x.TenantId == CurrentTenantId && x.Deleted == false);
    }
}

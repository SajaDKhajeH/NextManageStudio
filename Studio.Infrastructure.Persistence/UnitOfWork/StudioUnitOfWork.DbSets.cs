using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Entities.Tags;

namespace Studio.Infrastructure.Persistence.Context;

public partial class StudioUnitOfWork
{
    public DbSet<Tenant> Tenants => _context.Set<Tenant>();
    public DbSet<User> Users => _context.Set<User>();
    public DbSet<Role> Roles => _context.Set<Role>();
    public DbSet<UserRole> UserRoles => _context.Set<UserRole>();
    public DbSet<Item> Items => _context.Set<Item>();
    public DbSet<Category> Categories => _context.Set<Category>();
    public DbSet<Person> Persons => _context.Set<Person>();
    public DbSet<Family> Families => _context.Set<Family>();
    public DbSet<Child> Children => _context.Set<Child>();
    public DbSet<Invoice> Invoices => _context.Set<Invoice>();
    public DbSet<InvoiceDetail> InvoiceDetails => _context.Set<InvoiceDetail>();
    public DbSet<InvoiceChange> InvoiceChanges => _context.Set<InvoiceChange>();
    public DbSet<Product> Products => _context.Set<Product>();
    public DbSet<Permission> Permissions => _context.Set<Permission>();
    public DbSet<DataPermission> DataPermissions => _context.Set<DataPermission>();
    public DbSet<Page> Pages => _context.Set<Page>();
    public DbSet<Setting> Settings => _context.Set<Setting>();
    public DbSet<Holiday> Holidays => _context.Set<Holiday>();
    public DbSet<Notification> Notifications => _context.Set<Notification>();
    public DbSet<NotificationSchedule> NotificationSchedules => _context.Set<NotificationSchedule>();
    public DbSet<NotificationTemplate> NotificationTemplates => _context.Set<NotificationTemplate>();
    public DbSet<Cost> Costs => _context.Set<Cost>();
    public DbSet<Transaction> Transactions => _context.Set<Transaction>();
    public DbSet<OnlinePayment> OnlinePayments => _context.Set<OnlinePayment>();
    public DbSet<ShortUrl> ShortUrls => _context.Set<ShortUrl>();
    public DbSet<Schedule> Schedules => _context.Set<Schedule>();
    public DbSet<Domain.Entities.File> Files => _context.Set<Domain.Entities.File>();
    public DbSet<Project> Projects => _context.Set<Project>();
    public DbSet<ProjectTime> ProjectTimes => _context.Set<ProjectTime>();
    public DbSet<ProjectProjectType> ProjectProjectTypes => _context.Set<ProjectProjectType>();
    public DbSet<ProjectLog> ProjectLogs => _context.Set<ProjectLog>();
    public DbSet<ProjectDesc> ProjectDescs => _context.Set<ProjectDesc>();
    public DbSet<ProjectPhoto> ProjectPhotos => _context.Set<ProjectPhoto>();
    public DbSet<ProjectStatus> ProjectStatuses => _context.Set<ProjectStatus>();
    public DbSet<ProjectCheckListItem> ProjectCheckListItems => _context.Set<ProjectCheckListItem>();
    public DbSet<ProjectAcceptedRule> ProjectAcceptedRules => _context.Set<ProjectAcceptedRule>();
    public DbSet<ViewFamily> ViewFamilies => _context.Set<ViewFamily>();
    public DbSet<TagGroup> TagGroups => _context.Set<TagGroup>();
    public DbSet<Tag> Tags => _context.Set<Tag>();
    public DbSet<FamilyTag> FamilyTags => _context.Set<FamilyTag>();
    public DbSet<ProjectTag> ProjectTags => _context.Set<ProjectTag>();
    public DbSet<AuthKey> AuthKeys => _context.Set<AuthKey>();
    public DbSet<OTPRateLimit> OTPRateLimits => _context.Set<OTPRateLimit>();
    public DbSet<StudioWorkDay> StudioWorkDays => _context.Set<StudioWorkDay>();
    public DbSet<CustomerFileReaction> CustomerFileReactions => _context.Set<CustomerFileReaction>();
}

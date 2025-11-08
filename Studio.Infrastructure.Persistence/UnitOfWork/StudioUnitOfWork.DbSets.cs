using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;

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
    public DbSet<ProjectLog> ProjectLogs => _context.Set<ProjectLog>();
    public DbSet<ProjectDesc> ProjectDescs => _context.Set<ProjectDesc>();
    public DbSet<ProjectExpense> ProjectExpenses => _context.Set<ProjectExpense>();
    public DbSet<ProjectFile> ProjectFiles => _context.Set<ProjectFile>();
    public DbSet<ProjectStatus> ProjectStatuses => _context.Set<ProjectStatus>();
    public DbSet<ProjectCheckListItem> ProjectCheckListItems => _context.Set<ProjectCheckListItem>();
    public DbSet<ProjectAcceptedRule> ProjectAcceptedRules => _context.Set<ProjectAcceptedRule>();
    public DbSet<ViewFamily> ViewFamilies => _context.Set<ViewFamily>();
}
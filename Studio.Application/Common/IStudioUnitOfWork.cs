using Microsoft.EntityFrameworkCore.Storage;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Common;

public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken);
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}

public interface IStudioUnitOfWork : IUnitOfWork
{
    public void UseTenant(int tenantId);
    public DbSet<Tenant> Tenants { get; }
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
    public DbSet<Notification> Notifications { get; }
    public DbSet<NotificationSchedule> NotificationSchedules { get; }
    public DbSet<NotificationTemplate> NotificationTemplates { get; }
    public DbSet<Cost> Costs { get; }
    public DbSet<Transaction> Transactions { get; }
    public DbSet<OnlinePayment> OnlinePayments { get; }
    public DbSet<ShortUrl> ShortUrls { get; }
    public DbSet<Schedule> Schedules { get; }
    public DbSet<Domain.Entities.File> Files { get; }
    public DbSet<Project> Projects { get; }
    public DbSet<ProjectLog> ProjectLogs { get; }
    public DbSet<ProjectDesc> ProjectDescs { get; }
    public DbSet<ProjectExpense> ProjectExpenses { get; }
    public DbSet<ProjectFile> ProjectFiles { get; }
    public DbSet<ProjectStatus> ProjectStatuses { get; }
    public DbSet<ProjectCheckListItem> ProjectCheckListItems { get; }
    public DbSet<ProjectAcceptedRule> ProjectAcceptedRules { get; }
    public DbSet<ViewFamily> ViewFamilies { get; }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Permissions;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Permissions;

public class DataPermissionConfig : IEntityTypeConfiguration<DataPermission>
{
    public void Configure(EntityTypeBuilder<DataPermission> entity)
    {
        entity.SetBaseEntityConfig();

        // APP-002 / PERSIST-11: RowId refers to a different table per Category, and removed rows are soft-deleted, so the
        // uniqueness is per tenant + user-role + category + row among live rows.
        entity.HasIndex(e => new { e.TenantId, e.UserRoleId, e.Category, e.RowId })
            .IsUnique()
            .HasFilter("[Deleted] = 0")
            .HasDatabaseName("UX_DataPermission_TenantId_UserRoleId_Category_RowId");
    }
}
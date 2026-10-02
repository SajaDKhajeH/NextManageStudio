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

        entity.HasIndex(e => new { e.UserRoleId, e.RowId })
        .IsUnique();
    }
}
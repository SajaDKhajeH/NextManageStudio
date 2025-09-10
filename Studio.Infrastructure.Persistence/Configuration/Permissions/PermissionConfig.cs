using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Permissions;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Permissions;

public class PermissionConfig : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.HasOne(x => x.Page)
            .WithMany()
            .HasForeignKey(x => x.PageId)
            .HasConstraintName("FK_Permission_Page_PageId")
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.UserRole)
            .WithMany()
            .HasForeignKey(x => x.UserRoleId)
            .HasConstraintName("FK_Permission_UserRole_UserRoleId")
            .OnDelete(DeleteBehavior.NoAction);

    }
}

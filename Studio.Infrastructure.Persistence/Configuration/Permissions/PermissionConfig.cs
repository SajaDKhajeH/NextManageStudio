using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Permissions;

namespace Studio.Infrastructure.Persistence.Configuration.Permissions;

public class PermissionConfig : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> entity)
    {
        entity.HasKey(p => p.Id);


        entity.Property(p => p.CreationBy)
               .IsRequired();

        entity.Property(p => p.CreationTime)
            .HasColumnType("datetime2(0)")
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");
    }
}

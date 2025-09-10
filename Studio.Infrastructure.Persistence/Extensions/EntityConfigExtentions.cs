using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Common;

namespace Studio.Infrastructure.Persistence.Extensions;

internal static class EntityConfigExtentions
{
    public static void SetBaseEntityConfig<T>(this EntityTypeBuilder<T> entity) where T : BaseEntity
    {
        entity.SetCreatableEntityConfig();

        entity.Property(e => e.TenantId)
           .HasColumnType("int")
           .IsRequired();


        entity.Property(e => e.ModifiedTime)
                .HasColumnType("datetime2(0)");

        entity.Property(e => e.Deleted)
            .HasColumnType("bit")
            .HasDefaultValue(false)
            .IsRequired();

        entity.Property(e => e.DeletedTime)
            .HasColumnType("datetime2(0)");
    }
    public static void SetCreatableEntityConfig<T>(this EntityTypeBuilder<T> entity) where T : CreateableEntity
    {

        entity.Property(e => e.CreationTime)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired();

        entity.Property(e => e.CreatedById)
            .IsRequired();

        entity.HasOne(x => x.CreatedBy)
            .WithMany()
            .HasForeignKey(x => x.CreatedById)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

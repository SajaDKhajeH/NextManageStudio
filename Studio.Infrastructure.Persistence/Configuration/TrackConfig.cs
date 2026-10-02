using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TrackConfig : IEntityTypeConfiguration<Track>
{
    public void Configure(EntityTypeBuilder<Track> entity)
    {
        entity.SetBaseEntityConfig();

        entity.HasKey(x => x.Id);

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .HasConstraintName("FK_Track_Family_FamilyId")
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Type)
            .WithMany()
            .HasForeignKey(x => x.TypeId)
            .HasConstraintName("FK_Track_Item_TypeId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.CloseReason)
            .WithMany()
            .HasForeignKey(x => x.CloseReasonId)
            .HasConstraintName("FK_Track_Item_CloseReasonId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.ClosedBy)
            .WithMany()
            .HasForeignKey(x => x.ClosedById)
            .HasConstraintName("FK_Track_User_ClosedById")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasMany(x => x.Details)
            .WithOne(x => x.Track)
            .HasForeignKey(x => x.TrackId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(x => x.FamilyId);
        entity.HasIndex(x => x.TypeId);
        entity.HasIndex(x => x.IsCaseClosed);
    }
}

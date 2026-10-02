using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TrackDetailConfig : IEntityTypeConfiguration<TrackDetail>
{
    public void Configure(EntityTypeBuilder<TrackDetail> entity)
    {
        entity.SetBaseEntityConfig();

        entity.HasKey(x => x.Id);

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.Time)
            .HasMaxLength(5)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.NextDate)
            .HasMaxLength(10)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(x => x.NextTime)
            .HasMaxLength(5)
            .IsUnicode(false)
            .IsRequired(false);

        entity.Property(x => x.Desc)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.MiladiDate)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(x => x.NextMiladiDate)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.HasOne(x => x.NextTrackBy)
            .WithMany()
            .HasForeignKey(x => x.NextTrackById)
            .HasConstraintName("FK_TrackDetail_User_NextTrackById")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => x.TrackId);
        entity.HasIndex(x => x.NextTrackById);
        entity.HasIndex(x => x.NextMiladiDate);
    }
}

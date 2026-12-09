using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.ReleaseNotes;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ReleaseNoteConfig : IEntityTypeConfiguration<ReleaseNote>
{
    public void Configure(EntityTypeBuilder<ReleaseNote> entity)
    {
        entity.ToTable("ReleaseNote");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ReleaseDate).HasColumnType("date").IsRequired();
        entity.HasIndex(x => x.ReleaseDate).IsUnique();
    }
}

public class ReleaseNoteItemConfig : IEntityTypeConfiguration<ReleaseNoteItem>
{
    public void Configure(EntityTypeBuilder<ReleaseNoteItem> entity)
    {
        entity.ToTable("ReleaseNoteItem");
        entity.HasKey(x => x.Id);
        entity.HasOne(x => x.ReleaseNote).WithMany().HasForeignKey(x => x.ReleaseNoteId).OnDelete(DeleteBehavior.Cascade);
        entity.Property(x => x.Key).HasDefaultValueSql("NEWID()");
        entity.HasIndex(x => x.Key).IsUnique();
        entity.Property(x => x.Category).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Area).HasMaxLength(ReleaseNoteItem.AreaMaxLength).IsRequired();
        entity.Property(x => x.Title).HasMaxLength(ReleaseNoteItem.TitleMaxLength).IsRequired();
        entity.Property(x => x.Description).HasMaxLength(ReleaseNoteItem.DescriptionMaxLength);
        entity.Property(x => x.PublishedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ModifiedAtUtc).HasColumnType("datetime2(0)");
        entity.HasIndex(x => new { x.Status, x.ReleaseNoteId });
    }
}

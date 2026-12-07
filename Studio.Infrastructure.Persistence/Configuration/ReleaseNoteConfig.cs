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
        entity.Property(x => x.Category).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Area).HasMaxLength(ReleaseNoteItem.AreaMaxLength).IsRequired();
        entity.Property(x => x.Title).HasMaxLength(ReleaseNoteItem.TitleMaxLength).IsRequired();
        entity.Property(x => x.Description).HasMaxLength(ReleaseNoteItem.DescriptionMaxLength);
        entity.Property(x => x.SourceCommits).HasMaxLength(ReleaseNoteItem.SourceCommitsMaxLength);
        entity.Property(x => x.PublishedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ModifiedAtUtc).HasColumnType("datetime2(0)");
        entity.HasIndex(x => new { x.Status, x.ReleaseNoteId });
    }
}

public class ReleaseNoteBatchConfig : IEntityTypeConfiguration<ReleaseNoteBatch>
{
    public void Configure(EntityTypeBuilder<ReleaseNoteBatch> entity)
    {
        entity.ToTable("ReleaseNoteBatch");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Repo).HasMaxLength(ReleaseNoteBatch.RepoMaxLength).IsUnicode(false).IsRequired();
        entity.Property(x => x.FromSha).HasMaxLength(ReleaseNoteBatch.ShaMaxLength).IsUnicode(false).IsRequired();
        entity.Property(x => x.ToSha).HasMaxLength(ReleaseNoteBatch.ShaMaxLength).IsUnicode(false).IsRequired();
        entity.Property(x => x.Generator).HasMaxLength(ReleaseNoteBatch.GeneratorMaxLength).IsUnicode(false).IsRequired();
        entity.Property(x => x.CommitsJson).IsRequired();
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)").IsRequired();
        // Idempotency of CI re-runs: one row per processed range.
        entity.HasIndex(x => new { x.Repo, x.ToSha, x.FromSha }).IsUnique();
    }
}

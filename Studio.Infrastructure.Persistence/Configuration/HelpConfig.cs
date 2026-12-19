using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Help;

namespace Studio.Infrastructure.Persistence.Configuration;

public class HelpPageConfig : IEntityTypeConfiguration<HelpPage>
{
    public void Configure(EntityTypeBuilder<HelpPage> entity)
    {
        entity.ToTable("HelpPage");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.PageKey).HasMaxLength(HelpPage.KeyMaxLength).IsRequired();
        entity.Property(x => x.Title).HasMaxLength(HelpPage.TitleMaxLength).IsRequired();
        entity.Property(x => x.Category).HasMaxLength(HelpPage.CategoryMaxLength).IsRequired();
        entity.HasIndex(x => x.PageKey).IsUnique();
    }
}

public class HelpPageVersionConfig : IEntityTypeConfiguration<HelpPageVersion>
{
    public void Configure(EntityTypeBuilder<HelpPageVersion> entity)
    {
        entity.ToTable("HelpPageVersion");
        entity.HasKey(x => x.Id);
        entity.HasOne(x => x.HelpPage).WithMany().HasForeignKey(x => x.HelpPageId).OnDelete(DeleteBehavior.Cascade);
        entity.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.ContentJson).IsRequired();
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ModifiedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.PublishedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.CreatedByName).HasMaxLength(200);
        entity.Property(x => x.ModifiedByName).HasMaxLength(200);
        entity.HasIndex(x => new { x.HelpPageId, x.VersionNo }).IsUnique();
        // At most one draft and one published version per page, enforced by the database.
        entity.HasIndex(x => x.HelpPageId).IsUnique().HasDatabaseName("UX_HelpPageVersion_Draft").HasFilter("[Status] = 0");
        entity.HasIndex(x => x.HelpPageId).IsUnique().HasDatabaseName("UX_HelpPageVersion_Published").HasFilter("[Status] = 1");
    }
}

public class HelpImageConfig : IEntityTypeConfiguration<HelpImage>
{
    public void Configure(EntityTypeBuilder<HelpImage> entity)
    {
        entity.ToTable("HelpImage");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Key).HasDefaultValueSql("NEWID()");
        entity.HasIndex(x => x.Key).IsUnique();
        entity.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        entity.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
        entity.Property(x => x.Data).IsRequired();
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.CreatedByName).HasMaxLength(200);
    }
}
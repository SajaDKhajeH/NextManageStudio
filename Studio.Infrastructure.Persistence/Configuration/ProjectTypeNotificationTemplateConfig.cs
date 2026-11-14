using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ProjectTypeNotificationTemplateConfig : IEntityTypeConfiguration<ProjectTypeNotificationTemplate>
{
    public void Configure(EntityTypeBuilder<ProjectTypeNotificationTemplate> entity)
    {
        entity.SetBaseEntityConfig();

        // Same limits as NotificationTemplate.Key / TemplateText.
        entity.Property(x => x.Key)
            .IsRequired()
            .IsUnicode(false)
            .HasMaxLength(31);

        entity.Property(x => x.TemplateText)
            .IsRequired()
            .HasMaxLength(4000);

        entity.Property(x => x.Active).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.SendToMother).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.SendToFather).IsRequired().HasDefaultValue(false);

        entity.HasOne(x => x.ProjectType)
            .WithMany()
            .HasForeignKey(x => x.ProjectTypeId)
            .OnDelete(DeleteBehavior.Cascade);

        // One live override per tenant / project type / message key.
        entity.HasIndex(x => new { x.TenantId, x.ProjectTypeId, x.Key })
            .IsUnique()
            .HasFilter("[Deleted] = 0");
    }
}

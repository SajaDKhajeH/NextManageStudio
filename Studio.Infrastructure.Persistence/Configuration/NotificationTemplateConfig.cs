using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class NotificationTemplateConfig : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> entity)
    {
        entity.SetBaseEntityConfig();

        entity
            .Property(d => d.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity
            .Property(d => d.Priority)
            .IsRequired()
            .HasDefaultValue(0);

        entity
            .Property(d => d.DescForUser)
            .IsRequired(false)
            .HasMaxLength(4000);

        entity
        .Property(d => d.SendToFather)
        .IsRequired()
        .HasDefaultValue(false);

        entity
        .Property(d => d.SendToMother)
        .IsRequired()
        .HasDefaultValue(false);

        entity
        .Property(d => d.Keywords)
        .IsRequired(false)
        .HasMaxLength(511);

        entity
        .Property(d => d.Key)
        .IsRequired(true)
        .IsUnicode(false)
        .HasMaxLength(31);

        //entity
        //    .HasOne(d => d.ProjectType)
        //    .WithMany()
        //    .HasForeignKey(d => d.ProjectTypeId)
        //    .OnDelete(DeleteBehavior.SetNull);

        //// برای هر (نوع پروژه + کلید) فقط یک قالب اختصاصی؛ قالب‌های سراسری (ProjectTypeId == null) محدود نمی شوند
        //entity
        //    .HasIndex(d => new { d.ProjectTypeId, d.TenantId, d.Key })
        //    .IsUnique()
        //    .HasFilter("[ProjectTypeId] IS NOT NULL AND [Deleted] = 0");

        entity
            .Property(d => d.TemplateText)
            .HasMaxLength(4000)
            .IsRequired();

        entity
            .HasMany(x => x.Users)
            .WithMany(x => x.NotificationTemplates);
    }
}

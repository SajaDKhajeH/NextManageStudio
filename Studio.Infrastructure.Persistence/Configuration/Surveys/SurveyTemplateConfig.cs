using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Surveys;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Surveys;

public class SurveyTemplateConfig : IEntityTypeConfiguration<SurveyTemplate>
{
    public void Configure(EntityTypeBuilder<SurveyTemplate> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Type).HasConversion<byte>().IsRequired();
        entity.Property(x => x.DraftQuestionsJson).IsRequired();

        entity.HasOne(x => x.PublishedVersion)
            .WithMany()
            .HasForeignKey(x => x.PublishedVersionId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => x.TenantId);
    }
}

public class SurveyTemplateVersionConfig : IEntityTypeConfiguration<SurveyTemplateVersion>
{
    public void Configure(EntityTypeBuilder<SurveyTemplateVersion> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        entity.Property(x => x.QuestionsJson).IsRequired();

        entity.HasOne(x => x.Template)
            .WithMany(x => x.Versions)
            .HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.NoAction);

        // Concurrency: two simultaneous publishes cannot both claim the same version number.
        entity.HasIndex(x => new { x.TenantId, x.TemplateId, x.Number }).IsUnique();
    }
}

public class SurveyRuleConfig : IEntityTypeConfiguration<SurveyRule>
{
    public void Configure(EntityTypeBuilder<SurveyRule> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Event).HasConversion<byte>().IsRequired();
        entity.Property(x => x.Receiver).HasConversion<byte>().IsRequired();
        entity.Property(x => x.Mode).HasConversion<byte>().IsRequired();

        entity.HasOne(x => x.Template)
            .WithMany()
            .HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => new { x.TenantId, x.Event });
        entity.Property(x => x.Reminder).HasDefaultValue(true);
        entity.HasIndex(x => new { x.TenantId, x.ProjectStatusId });
    }
}

public class SurveyRuleProjectTypeConfig : IEntityTypeConfiguration<SurveyRuleProjectType>
{
    public void Configure(EntityTypeBuilder<SurveyRuleProjectType> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.HasOne(x => x.Rule)
            .WithMany(r => r.ProjectTypes)
            .HasForeignKey(x => x.RuleId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(x => new { x.RuleId, x.ProjectTypeId }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.ProjectTypeId });
    }
}

public class SurveySettingConfig : IEntityTypeConfiguration<SurveySetting>
{
    public void Configure(EntityTypeBuilder<SurveySetting> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.DeliveryPolicy).HasConversion<byte>().IsRequired();
        entity.Property(x => x.SmsInitialText).HasMaxLength(500).IsRequired();
        entity.Property(x => x.SmsReminderText).HasMaxLength(500).IsRequired();

        // One settings row per tenant, enforced by the database.
        entity.HasIndex(x => x.TenantId).IsUnique();
    }
}

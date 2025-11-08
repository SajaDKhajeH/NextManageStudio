using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectAcceptedRuleConfig : IEntityTypeConfiguration<ProjectAcceptedRule>
{
    public void Configure(EntityTypeBuilder<ProjectAcceptedRule> entity)
    {
        entity.SetBaseEntityConfig();
        
        entity.Property(x => x.AcceptedDesc)
            .HasMaxLength(4000)
            .IsRequired();
    }
}

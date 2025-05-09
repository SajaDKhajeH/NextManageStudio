using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration
{
    public class RoleConfig : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            var id = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF");
            builder.HasData(
             new Role
             {
                 Id = 1,
                 RoleId = 1,
                 UserId = id
             });
        }
    }
}

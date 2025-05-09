using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration
{
    public class RoleConfig : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.HasData(
             new Role
             {
                 Id = 1,
                 RoleId = 1,
                 UserId = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF")
             });

            builder.HasData(
          new Role
          {
              Id = 2,
              RoleId = 5,
              UserId = new Guid("98377E94-9A06-4592-8B76-45B4536839C8")
          });
        }
    }
}

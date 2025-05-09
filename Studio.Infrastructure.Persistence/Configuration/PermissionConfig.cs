using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Permissions;

namespace Studio.Infrastructure.Persistence.Configuration
{
    public class PermissionConfig : IEntityTypeConfiguration<Permission>
    {
        public void Configure(EntityTypeBuilder<Permission> builder)
        {
            builder.HasKey(p => p.Id);


            builder.Property(p => p.CreationBy)
                   .IsRequired();

            builder.Property(p => p.CreationTime)
                   .HasDefaultValueSql("GETDATE()");

            //builder.HasOne<Page>()
            //       .WithMany()
            //       .HasForeignKey(p => p.PageId)
            //       .OnDelete(DeleteBehavior.NoAction);

            //builder.HasOne<User>()
            //       .WithMany()
            //       .HasForeignKey(p => p.UserId)
            //       .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

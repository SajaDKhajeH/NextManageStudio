using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Permissions;

namespace Studio.Infrastructure.Persistence.Configuration.Permissions
{
    public class PageConfig : IEntityTypeConfiguration<Page>
    {
        public void Configure(EntityTypeBuilder<Page> builder)
        {
            builder.HasKey(p => p.Id);

            builder.Property(p => p.Title)
            .HasMaxLength(110)
            .IsRequired();

            builder.Property(p => p.Name)
            .HasMaxLength(110);

            builder.Property(p => p.Priority)
            .IsRequired(true);

            builder.Property(p => p.ShowOnMenu)
            .HasDefaultValue(true);

            builder.HasData(
            new Page { Id = 1, Title = "داشبورد", Name = "Dashboard.aspx", Priority = 1, ShowOnMenu = true },
            new Page { Id = 2, Title = "مدیریت پرسنل", Name = "Personnel.aspx", Priority = 2, ShowOnMenu = true },
            new Page { Id = 3, Title = "مدیریت خانواده ها", Name = "Family.aspx", Priority = 3, ShowOnMenu = true },
            new Page { Id = 4, Title = "مدیریت فاکتورها", Name = "ManageInvoice.aspx", Priority = 4, ShowOnMenu = true },
            new Page { Id = 5, Title = "وضعیت فاکتورها", Name = "RequestStatus.aspx", Priority = 5, ShowOnMenu = true },
            new Page { Id = 6, Title = "مدیریت پرداختی ها", Name = "FactorPaids.aspx", Priority = 6, ShowOnMenu = true },
            new Page { Id = 7, Title = "مدیریت کالاها", Name = "Products.aspx", Priority = 7, ShowOnMenu = true },
            new Page { Id = 8, Title = "هزینه ها", Name = "Cost.aspx", Priority = 8, ShowOnMenu = true },
            new Page { Id = 9, Title = "ارسال پیامک", Name = "SendSms.aspx", Priority = 9, ShowOnMenu = true },
            new Page { Id = 10, Title = "صف پیامک", Name = "QueueSMS.aspx", Priority = 10, ShowOnMenu = true },
            new Page { Id = 11, Title = "اطلاعات پایه", Name = "BasicData.aspx", Priority = 11, ShowOnMenu = true },
            new Page { Id = 12, Title = "گزارش ها", Name = "Reports.aspx", Priority = 12, ShowOnMenu = true },
            new Page { Id = 13, Title = "ثبت فاکتور", Name = "AddEditFactor.aspx", Priority = 5, ShowOnMenu = false },
            new Page { Id = 14, Title = "تنظیمات نوبت دهی آنلاین", Name = "OnlineAppointmentSettings.aspx", Priority = 11, ShowOnMenu = true },
            new Page { Id = 15, Title = "دسترسی ها", Name = "Permission.aspx", Priority = 13, ShowOnMenu = true }
            );
        }
    }
}

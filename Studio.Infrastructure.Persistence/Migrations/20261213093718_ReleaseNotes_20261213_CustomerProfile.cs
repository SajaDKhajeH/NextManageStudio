using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261213_CustomerProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 13),
                (ReleaseNoteCategory.Feature, "مشتریان", "پرونده کامل مشتری",
                    "با کلیک روی نام مشتری در فهرست خانواده‌ها، پروژه‌ها، فاکتورها و پیگیری‌ها، همه اطلاعات او یک‌جا دیده می‌شود: خانواده و مناسبت‌ها، نوبت‌ها، پروژه‌ها، وضعیت مالی، پیگیری‌ها، پیامک‌ها و خط زمانی. از همان صفحه می‌توانید اطلاعات مشتری را ویرایش کنید، پروژه جدید ثبت کنید یا بدهی را دریافت کنید. مدیر همیشه دسترسی دارد و دسترسی منشی را می‌توان از مدیریت پرسنل («پرونده مشتری») تغییر داد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

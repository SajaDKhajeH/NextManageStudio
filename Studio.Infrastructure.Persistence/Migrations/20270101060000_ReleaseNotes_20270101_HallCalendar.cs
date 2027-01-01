using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20270101_HallCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2027, 1, 1),
                (ReleaseNoteCategory.Fix, "نوبت‌دهی", "تعطیلی یک سالن، سالن‌های دیگر را نمی‌بندد",
                    "وقتی در تقویم یک سالن روزی را تعطیل می‌کردید، آن روز در داشبورد برای همهٔ سالن‌ها تعطیل دیده می‌شد. حالا هر سالن فقط با تقویم خودش باز و بسته می‌شود."),
                (ReleaseNoteCategory.Fix, "اطلاعات پایه", "انتخاب پرسنل در تقویم سالن",
                    "وقتی پشت سر هم تقویم چند سالن را باز می‌کردید، انتخاب پرسنل در «الگوی سریع کل ماه» گاهی کار نمی‌کرد. این مشکل برطرف شد. همچنین تا برنامهٔ سالن کامل خوانده نشده، دکمهٔ ذخیره فعال نمی‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261230_StepAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 30),
                (ReleaseNoteCategory.Improvement, "مدیریت پرسنل", "دسترسی ساده‌تر به مراحل عکس، فیلم و آلبوم",
                    "در تنظیمات دسترسی، برای هر مرحله فقط «مشاهده» را تیک می‌زنید. هر کس مرحله‌ای را ببیند، می‌تواند کارت را از آن جلو یا عقب ببرد؛ ستون‌های جداگانهٔ جابه‌جایی برداشته شد. اگر کسی نباید کارتی را جابه‌جا کند، تیک مشاهدهٔ آن مرحله را بردارید. بخش «وضعیت پروژه» هم که اثری نداشت، از این پنجره حذف شد."),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس، فیلم و آلبوم", "مرحلهٔ تازه و کارت‌های مرحلهٔ اول",
                    "مرحله‌ای که تازه اضافه می‌کنید، برای همکارانی که به همان صفحه دسترسی دارند از اول باز است. منشی هم می‌تواند کارتی را که هنوز جابه‌جا نشده، از مرحلهٔ اول جلو ببرد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

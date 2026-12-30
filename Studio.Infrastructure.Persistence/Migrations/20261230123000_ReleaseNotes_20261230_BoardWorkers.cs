using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261230_BoardWorkers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 30),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس، فیلم و آلبوم", "نام طراح و تدوینگر در نگاه اول",
                    "روی کارت پروژه، مدیر و منشی نام طراح یا تدوینگر هر تایم را بدون باز کردن آن، زیر تاریخ و ساعت می‌بینند. اگر کسی تعیین نشده باشد، «بدون طراح» یا «بدون تدوینگر» با رنگ هشدار نوشته می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261230_AlertCenter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 30),
                (ReleaseNoteCategory.Feature, "مرکز هشدارها", "مرکز هشدارها برای همهٔ آتلیه‌ها",
                    "کارهای دیرشده یا فراموش‌شده یک‌جا نشان داده می‌شوند: تحویل عکس، فیلم و آلبوم، تاریخ تحویل ثبت‌نشده، تیم اجرایی مشخص‌نشده، پیگیری، بیعانه، بدهی و چک. از اول خاموش است؛ مدیر قوانین آماده را می‌بیند، عددها را تغییر می‌دهد و خودش روشن می‌کند."),
                (ReleaseNoteCategory.Feature, "مرکز هشدارها", "هشدار کارهای خود طراح و تدوینگر",
                    "وقتی مدیر مرکز هشدارها را روشن کند، طراح و تدوینگر هشدار نزدیک شدن یا گذشتن تاریخ تحویل و اصلاحیهٔ کارهای خودشان را می‌بینند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

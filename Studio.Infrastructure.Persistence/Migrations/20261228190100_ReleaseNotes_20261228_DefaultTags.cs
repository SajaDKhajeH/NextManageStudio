using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_DefaultTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Feature, "مشتریان", "تگ‌های آماده برای شغل و تحصیلات",
                    "مجموعه‌هایی که تا امروز هیچ گروه تگی نساخته بودند و مجموعه‌های تازه، چهار گروه تگ آماده دارند: شغل خانم، شغل آقا، تحصیلات خانم و تحصیلات آقا. آن‌ها را در فرم مشتری انتخاب کنید، برای ارسال پیامک با آن‌ها فیلتر بگیرید یا در قالب قرارداد استفاده کنید. فهرست‌ها در اطلاعات پایه قابل تغییرند."),
                (ReleaseNoteCategory.Improvement, "مشتریان", "نام گروه کنار تگ مشتری",
                    "در ارسال پیامک، ماندهٔ حساب مشتریان، پروندهٔ مشتری و پیگیری، نام گروه هم کنار تگ نوشته می‌شود؛ مثلاً «شغل آقا: مهندس»."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

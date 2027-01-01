using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20270101_TypeFilterAndCustomerLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2027, 1, 1),
                (ReleaseNoteCategory.Feature, "آماده‌سازی عکس، فیلم و آلبوم", "فیلتر نوع پروژه در مراحل آماده‌سازی",
                    "در صفحه‌های آماده‌سازی عکس، فیلم و آلبوم می‌توانید نوع پروژه را انتخاب کنید تا فقط همان پروژه‌ها نمایش داده شوند."),
                (ReleaseNoteCategory.Feature, "مشتریان", "باز کردن پروندهٔ مشتری با زدن روی نام او",
                    "مدیر و منشی در تقویم نوبت‌ها، مراحل آماده‌سازی، پرداخت‌ها، چک‌ها، پیگیری‌ها، گزارش‌ها و فهرست‌های دیگر با زدن روی نام مشتری پروندهٔ او را باز می‌کنند. نقش‌های دیگر این لینک را نمی‌بینند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}

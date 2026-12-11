using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_ReleaseNotesModal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Feature, "سامانه", "پنجرهٔ خلاصهٔ به‌روزرسانی‌ها هنگام ورود",
                    "وقتی به‌روزرسانی تازه‌ای منتشر شود، هنگام ورود به سامانه یک پنجرهٔ کوتاه خلاصهٔ تغییرات را نشان می‌دهد. می‌توانید جزئیات را ببینید، بعداً به آن سر بزنید یا نمایش پنجره را خاموش کنید."),
                (ReleaseNoteCategory.Improvement, "سامانه", "صفحهٔ به‌روزرسانی‌ها زیباتر و خواناتر شد",
                    "صفحهٔ به‌روزرسانی‌ها در رایانه حالا کل صفحه را پر می‌کند و با فیلتر کنار صفحه، خط زمانی و کارت‌های رنگی دسته‌بندی‌شده نمایش داده می‌شود. نام «تازه‌ها» هم در همه‌جا به «به‌روزرسانی‌ها» تغییر کرد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

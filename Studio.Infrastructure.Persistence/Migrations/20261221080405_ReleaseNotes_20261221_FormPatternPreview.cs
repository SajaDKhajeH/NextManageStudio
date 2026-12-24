using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261221_FormPatternPreview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 21),
                (ReleaseNoteCategory.Improvement, "نوبت‌دهی", "پیش‌نمایش الگوهای فرم وب‌سایت",
                    "در «تنظیمات وب‌سایت ← الگوهای فرم» هر الگو نشان می‌دهد چه اطلاعاتی از مشتری گرفته می‌شود و با «پیش‌نمایش فرم» همان مراحلی را که مشتری روی گوشی می‌بیند مرور می‌کنید. فرم مشتری فقط از الگوی نوع عکاسی می‌آید و شعبه و سالن آن را تغییر نمی‌دهند؛ پس مثلاً برای عکاسی بارداری دیگر اطلاعات کودک خواسته نمی‌شود."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_InvoiceItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Fix, "فاکتور", "افزودن اقلام بیشتر به فاکتور",
                    "در پنجرهٔ ثبت فاکتور، وقتی یک گروه محصول بسته و دوباره باز می‌شد، محصولات آن دیگر به فاکتور اضافه نمی‌شدند. این مشکل برطرف شد و هر تعداد قلم را از هر گروه می‌توانید اضافه کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

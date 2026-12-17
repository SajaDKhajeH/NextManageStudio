using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_InvoiceTemplateRemove : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Improvement, "فاکتور", "امکان حذف قالب فاکتور",
                    "در صفحه قالب فاکتور با دکمه «حذف قالب» می‌توانید طرح اختصاصی را بردارید تا فاکتورها دوباره با شکل معمول چاپ شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261218_MaintenanceScreen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 18),
                (ReleaseNoteCategory.Feature, "عمومی", "صفحه‌ی «در حال به‌روزرسانی»",
                    "از این پس، هنگام به‌روزرسانی سیستم به‌جای خطا یا صفحه‌ی خالی، یک صفحه‌ی زیبا نمایش داده می‌شود که وضعیت را توضیح می‌دهد. اگر در حال کار با سیستم باشید، اطلاعات روی صفحه حفظ می‌شود و به‌محض آماده‌شدن، خودکار به کارتان برمی‌گردید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

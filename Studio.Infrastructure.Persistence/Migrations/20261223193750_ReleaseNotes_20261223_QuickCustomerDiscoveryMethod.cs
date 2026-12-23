using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261223_QuickCustomerDiscoveryMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 23),
                (ReleaseNoteCategory.Improvement, "نوبت‌دهی", "نحوه آشنایی در ثبت سریع مشتری",
                    "وقتی هنگام ثبت نوبت، مشتری جدید را سریع ثبت می‌کنید، حالا می‌توانید «نحوه آشنایی» او را هم همان‌جا انتخاب کنید. این گزینه اختیاری است و برای کل مشتری ثبت می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261216_ContractInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 16),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "فاکتورهای پروژه در قرارداد",
                    "فاکتورهای هر پروژه در قرارداد چاپی می‌آیند؛ هر فاکتور در یک جدول جدا. در ویرایش قالب قرارداد مشخص کنید کدام جدول و ستون‌ها با فاکتور پر شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

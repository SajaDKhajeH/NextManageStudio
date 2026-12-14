using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_InvoiceBalanceColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Improvement, "فاکتور", "مانده بدهی در مدیریت فاکتورها",
                    "در جدول مدیریت فاکتورها بعد از مبلغ قابل پرداخت، سه ستون «مانده بدهی فاکتور»، «مانده بدهی پروژه» و «مانده بدهی کل» اضافه شد. این ستون‌ها در نمایش موبایل و خروجی اکسل هم هستند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

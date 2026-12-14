using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_PaymentBreakdown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Improvement, "پرداخت", "مشاهده بابت هر پرداخت",
                    "در فهرست پرداختی‌ها برای هر پرداخت یک دکمه چشم اضافه شد. با زدن آن می‌بینید این پرداخت بابت کدام فاکتورها بوده، چه مبلغی از هر فاکتور را تسویه کرده و چه مقدار هنوز به‌عنوان پیش‌پرداخت یا اعتبار مشتری مانده است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

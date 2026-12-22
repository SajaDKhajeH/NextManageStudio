using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_ProjectOtherPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Improvement, "مالی", "پرداختی تقسیم‌شده بین چند پروژه",
                    "اگر یک پرداخت چند پروژه‌ی یک مشتری را تسویه کند، در هر پروژه با مبلغ کل و سهم هر پروژه و اعتبار آزاد دیده می‌شود، با ظاهر متفاوت؛ جمع پرداختی‌ها و مانده‌ی بدهکاری فقط سهم همان پروژه را حساب می‌کنند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261224_WebsiteLeads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 24),
                (ReleaseNoteCategory.Feature, "پیگیری مشتری", "درخواست‌های وب‌سایت در فهرست پیگیری",
                    "اگر وب‌سایت معرفی آتلیه به سامانه وصل شده باشد، هر درخواست تازه خودکار یک پرونده پیگیری با نوع «درخواست از وب‌سایت» می‌شود و همان روز در «پیگیری‌های من» مسئولش می‌آید. اگر مشتری از قبل با همان شماره ثبت شده باشد، پرونده برای همان مشتری باز می‌شود."),
                (ReleaseNoteCategory.Improvement, "پیگیری مشتری", "شماره تماس مادر در «پیگیری‌های من»",
                    "برای مشتری‌هایی که فقط شماره مادر ثبت شده است، حالا همان شماره در «پیگیری‌های من» نشان داده می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

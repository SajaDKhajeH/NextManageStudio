using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261226_ProjectFinanceRefresh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 26),
                (ReleaseNoteCategory.Fix, "پروژه‌ها", "به‌روز شدن مبالغ پس از تغییر فاکتور",
                    "در صفحه ویرایش پروژه، پس از ثبت، ویرایش یا حذف فاکتور یا پرداختی، همه مبالغ بخش مالی از جمله مانده پروژه و مانده بدهکاری همان لحظه به‌روز می‌شود و نیازی به باز کردن دوباره صفحه نیست."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

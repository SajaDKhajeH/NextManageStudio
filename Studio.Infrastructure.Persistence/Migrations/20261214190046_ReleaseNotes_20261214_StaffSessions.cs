using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_StaffSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Improvement, "عمومی", "خروج خودکار بعد از ۸ ساعت بی‌کاری",
                    "اگر ۸ ساعت با سامانه کار نکنید از حساب خارج می‌شوید. بدون «مرا به خاطر بسپار» هر ورود حداکثر ۱۲ ساعت و با آن حداکثر ۷ روز اعتبار دارد. با تغییر رمز، دستگاه‌های دیگر از حساب خارج می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

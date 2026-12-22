using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_TwoFactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Feature, "عمومی", "ورود دومرحله‌ای با برنامهٔ تأیید هویت",
                    "از «میز کار من» می‌توانید ورود دومرحله‌ای را فعال کنید تا بعد از رمز، کد ۶ رقمی برنامهٔ گوشی هم خواسته شود. ده کد پشتیبان برای وقتی که گوشی در دسترس نیست داده می‌شود. برای مدیر سیستم بعد از ۱۴ روز مهلت الزامی است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

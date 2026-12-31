using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261231_TeamRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 31),
                (ReleaseNoteCategory.Improvement, "پروژه‌ها", "طراح و تدوینگر در تیم اجرایی پروژه",
                    "حالا می‌توانید طراح، تدوینگر و مدیر را هم در تیم اجرایی هر تایم انتخاب کنید تا پیامک مراسم برای آن‌ها هم فرستاده شود. اگر ستون نقشی را در تیم اجرایی لازم ندارید، به پشتیبانی بگویید تا برای مجموعهٔ شما پنهان شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

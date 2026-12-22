using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261215_PasswordRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 15),
                (ReleaseNoteCategory.Improvement, "عمومی", "انتخاب رمز جدید هنگام بازیابی",
                    "در «رمز عبورم را فراموش کرده‌ام» پس از وارد کردن کد پیامکی، رمز جدید را خودتان انتخاب می‌کنید و دیگر رمز موقت پیامک نمی‌شود."),
                (ReleaseNoteCategory.Improvement, "عمومی", "تغییر رمز در اولین ورود",
                    "اگر رمز شما را مدیر یا پشتیبانی تعیین کرده باشد، هنگام ورود از شما خواسته می‌شود رمز دلخواه خودتان را جایگزین کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

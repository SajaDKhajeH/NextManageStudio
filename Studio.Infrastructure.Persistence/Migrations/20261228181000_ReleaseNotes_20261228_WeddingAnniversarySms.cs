using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_WeddingAnniversarySms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Feature, "پیامک‌ها", "پیامک تبریک سالگرد ازدواج",
                    "برای خانواده‌هایی که تاریخ ازدواجشان ثبت شده، هر سال می‌توانید پیامک تبریک سالگرد ازدواج بفرستید. این پیام در ابتدا خاموش است؛ از «اطلاعات پایه»، بخش «متن پیشفرض پیام ها»، متن دلخواهتان را بنویسید و آن را فعال کنید."),
                (ReleaseNoteCategory.Feature, "پیامک‌ها", "ارسال پیامک ماهگرد چند روز زودتر",
                    "برای هر پیامک ماهگرد، تولد فرزند و سالگرد ازدواج می‌توانید مشخص کنید چند روز زودتر (۰ تا ۱۰ روز) ارسال شود تا مشتری برای گرفتن نوبت فرصت داشته باشد. مقدار اولیه ۵ روز است؛ اگر در متن پیامک نوشته‌اید «امروز»، متن را اصلاح کنید یا عدد را صفر بگذارید."),
                (ReleaseNoteCategory.Fix, "پیامک‌ها", "اصلاح پیامک‌های ماهگرد و تولد",
                    "نام فرزند، آقا و خانم در متن پیامک‌های تبریک درست جایگزین می‌شود، تبریک تولد آقا و خانم در روز درست شمسی ارسال می‌شود و خانواده‌هایی که چند فرزند دارند برای هر فرزند پیامک جداگانه می‌گیرند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

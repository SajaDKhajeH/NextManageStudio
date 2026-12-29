using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_ProjectPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "آپلود عکس پروژه برای تأیید مشتری",
                    "اگر امکان «آپلود عکس پروژه» برای آتلیه فعال باشد، در صفحه پروژه می‌توانید چند عکس را با هم آپلود کنید. نسخه سبک عکس‌ها خودکار ساخته می‌شود و کد هر عکس همان نام فایل است. فضای مصرف‌شده و سقف آن در همان صفحه دیده می‌شود."),
                (ReleaseNoteCategory.Feature, "پنل مشتری", "تأیید عکس‌ها در پنل مشتری",
                    "مشتری عکس‌های پروژه‌اش را در پنل خودش می‌بیند و هر کدام را تأیید می‌کند یا با توضیح درخواست اصلاح می‌دهد. نتیجه و کد عکس‌های تأییدشده در صفحه پروژه نمایش داده می‌شود. اگر در پرونده مشتری تأیید عکس به تسویه وابسته باشد، مشتری تا تسویه نکند عکس‌ها را نمی‌بیند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

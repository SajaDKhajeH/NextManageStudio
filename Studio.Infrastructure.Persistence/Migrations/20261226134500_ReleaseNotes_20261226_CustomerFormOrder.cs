using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261226_CustomerFormOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 26),
                (ReleaseNoteCategory.Fix, "تنظیمات", "اعمال فوری ترتیب فرم‌های مشتری جدید",
                    "وقتی ترتیب اطلاعات کودک، مادر و پدر را در تنظیمات عوض و ذخیره می‌کنید، فرم ثبت مشتری جدید بلافاصله با ترتیب تازه باز می‌شود و دیگر لازم نیست چند دقیقه منتظر بمانید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

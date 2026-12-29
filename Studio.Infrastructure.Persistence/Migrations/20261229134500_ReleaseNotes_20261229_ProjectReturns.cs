using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_ProjectReturns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "ثبت علت برگشت در مراحل آماده‌سازی",
                    "وقتی کاری در صفحه‌های آماده‌سازی عکس، آلبوم و فیلم به مرحله قبل برمی‌گردد، علت برگشت پرسیده می‌شود. مدیر و منشی مشخص می‌کنند که اصلاحیه است یا نه. برگشت روی کارت دیده می‌شود و تعداد و سابقه برگشت‌ها می‌ماند."),
                (ReleaseNoteCategory.Feature, "مراحل آماده‌سازی", "اصلاحیه‌ها بالاتر از بقیه کارها",
                    "پروژه‌ای که برای اصلاح برگشته، برای طراح و تدوینگر بالای ستون خودش و با نشان «اصلاحیه» نمایش داده می‌شود. بعد از اصلاح، با دکمه «اصلاح انجام شد» یا با رسیدن کار به مرحله قبلی‌اش، نشان برداشته می‌شود."),
                (ReleaseNoteCategory.Feature, "هشدارها", "هشدار اصلاحیه برای مدیر و مسئول کار",
                    "در بالای همه صفحه‌ها، مدیر و منشی همه اصلاحیه‌های باز را می‌بینند و طراح و تدوینگر اصلاحیه‌های خودشان را. اگر مرکز هشدارها روشن باشد، اصلاحیه‌ها آنجا هم با قانون «پروژه برگشته برای اصلاح» می‌آیند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

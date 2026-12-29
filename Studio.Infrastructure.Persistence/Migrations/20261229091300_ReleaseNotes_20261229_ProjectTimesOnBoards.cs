using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_ProjectTimesOnBoards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "نمایش جدای تایم‌ها در آماده‌سازی عکس، آلبوم و فیلم",
                    "اگر پروژه چند تایم داشته باشد، طراح و تدوینگر اطلاعات هر تایم را جدا می‌بینند: تاریخ و سالن، تاریخ تحویل، توضیحات و جزئیات کار. هر نفر تایم‌های خودش و تایم‌های بدون مسئول را می‌بیند."),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "ثبت «انجام شد» برای هر تایم",
                    "طراح و تدوینگر می‌توانند کار هر تایم را جداگانه تمام‌شده ثبت کنند، بدون اینکه منتظر تایم‌های دیگر پروژه بمانند. در حقوق و پورسانت هم کار هر نفر با همین ثبت و با تاریخ خودش حساب می‌شود."),
                (ReleaseNoteCategory.Fix, "پروژه‌ها", "نمایش تاریخ تحویل روی کارت‌های آماده‌سازی",
                    "تاریخ تحویل عکس، آلبوم و فیلم روی کارت پروژه‌ها نمایش داده می‌شود و فیلتر «تحویل گذشته» و مرتب‌سازی «نزدیک‌ترین تحویل» روی همهٔ پروژه‌ها کار می‌کند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

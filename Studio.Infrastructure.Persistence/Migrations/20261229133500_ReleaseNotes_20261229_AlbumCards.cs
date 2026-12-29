using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_AlbumCards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی آلبوم", "مشخصات آلبوم روی کارت پروژه",
                    "در صفحه آماده‌سازی آلبوم، نوع، سایز، تعداد برگ، برگ اضافی، طراح و توضیح آلبوم روی خود کارت پروژه دیده می‌شود. اگر پروژه چند تایم داشته باشد، آلبوم هر تایم جدا نوشته می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

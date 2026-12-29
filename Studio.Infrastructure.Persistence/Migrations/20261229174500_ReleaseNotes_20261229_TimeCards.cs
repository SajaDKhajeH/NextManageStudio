using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_TimeCards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس، فیلم و آلبوم", "کارت‌های ساده‌تر با اطلاعات هر تایم",
                    "در صفحه‌های آماده‌سازی عکس، فیلم و آلبوم، نام مشتری بالای کارت است و زیر آن فقط تایم‌هایی می‌آید که همان کار را دارند. تاریخ، ساعت، لوکیشن، سالن، مسئول کار، تاریخ تحویل و مشخصات کار هر تایم روی خود کارت دیده می‌شود. کد عکس‌ها و توضیحات با یک دکمه باز می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

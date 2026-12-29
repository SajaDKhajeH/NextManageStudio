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
                    "در صفحه‌های آماده‌سازی عکس، فیلم و آلبوم، نام مشتری بالای کارت است و زیر آن فقط تایم‌هایی می‌آید که همان کار را دارند. هر تایم اول بسته است و لوکیشن، تاریخ و ساعت را نشان می‌دهد. با زدن روی آن، سالن، مسئول کار، تاریخ تحویل، مشخصات کار و دکمهٔ «انجام شد» همان‌جا باز می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261219_ChildLastName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 19),
                (ReleaseNoteCategory.Improvement, "مشتریان", "نام خانوادگی کودک ذخیره می‌شود",
                    "نام خانوادگی که برای کودک وارد می‌کنید حالا همراه اطلاعات خانواده نگه‌داری می‌شود و در قرارداد، به‌جای نام خانوادگی پدر، برای نام کودک استفاده می‌شود. اگر نام خانوادگی کودک را وارد نکنید، مثل قبل نام خانوادگی پدر می‌آید."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

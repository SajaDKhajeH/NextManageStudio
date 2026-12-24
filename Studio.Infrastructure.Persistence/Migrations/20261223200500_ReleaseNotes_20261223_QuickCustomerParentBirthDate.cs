using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261223_QuickCustomerParentBirthDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 23),
                (ReleaseNoteCategory.Fix, "نوبت‌دهی", "تاریخ تولد خانم و آقا در ثبت سریع مشتری",
                    "تاریخ تولد خانم و آقا که هنگام ثبت نوبت در فرم مشتری جدید وارد می‌کنید، حالا درست ذخیره می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

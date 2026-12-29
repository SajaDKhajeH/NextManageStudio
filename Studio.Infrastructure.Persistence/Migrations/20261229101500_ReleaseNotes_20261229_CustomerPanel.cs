using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_CustomerPanel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "پنل مشتری", "نمایش نوبت، پروژه و حساب مالی به مشتری",
                    "مشتری با شماره موبایل خودش وارد پنل می‌شود و نوبت‌ها، وضعیت پروژه‌ها، فاکتورها، پرداخت‌ها و مانده حسابش را می‌بیند. توضیحات داخلی آتلیه به مشتری نمایش داده نمی‌شود. نشانی پنل، دامنهٔ آتلیه با /panel در انتهای آن است."),
                (ReleaseNoteCategory.Feature, "پنل مشتری", "پرداخت آنلاین بدهی از پنل مشتری",
                    "اگر آتلیه درگاه پرداخت داشته باشد، مشتری بدهکار می‌تواند کل مانده حسابش را از پنل خودش آنلاین بپردازد و پرداخت همان لحظه در حساب او ثبت می‌شود."),
                (ReleaseNoteCategory.Feature, "پیامک‌ها", "لینک پنل مشتری در پیامک‌های نوبت",
                    "در متن پیامک‌های نوبت می‌توانید کلیدواژهٔ «لینک پنل مشتری» را بگذارید تا مشتری از داخل پیامک وارد پنلش شود. متن‌های فعلی شما تغییری نکرده است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

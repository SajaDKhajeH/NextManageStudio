using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_QuickAdd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Feature, "اطلاعات پایه", "ثبت سریع کنار فهرست‌ها",
                    "در فرم‌های نوبت، پرداخت، مشتری، پروژه، پیگیری، هزینه، کالا و لغو نوبت، کنار فهرست‌ها دکمهٔ «ثبت سریع» اضافه شد. اگر موردی مثل سالن، نحوه پرداخت، نحوه آشنایی یا برچسب در فهرست نیست، همان‌جا آن را بسازید؛ مورد تازه انتخاب می‌شود و بقیهٔ فرم دست نمی‌خورد. این دکمه برای کسانی دیده می‌شود که به صفحهٔ «اطلاعات پایه» دسترسی دارند."),
                (ReleaseNoteCategory.Improvement, "اطلاعات پایه", "تغییر اطلاعات پایه فقط با دسترسی",
                    "افزودن، ویرایش و حذف اطلاعات پایه و برچسب‌ها فقط برای مدیر و کسانی ممکن است که دسترسی صفحهٔ «اطلاعات پایه» را دارند. اگر همکاری به آن نیاز دارد، مدیر می‌تواند این دسترسی را به او بدهد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

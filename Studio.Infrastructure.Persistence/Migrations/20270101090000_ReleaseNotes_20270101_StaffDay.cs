using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20270101_StaffDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2027, 1, 1),
                (ReleaseNoteCategory.Feature, "میز کار من", "دیدن کار روزانهٔ پرسنل برای مدیر",
                    "مدیر در «میز کار من» تب «کار پرسنل» را دارد: ساعت ورود هر نفر به سیستم، کارهایی که در آن روز ثبت کرده، نوبت‌های برنامهٔ عکاس‌ها و کسانی که آن روز وارد نشده‌اند. روزهای قبل هم دیده می‌شود."),
                (ReleaseNoteCategory.Feature, "میز کار من", "مقدار قبل و بعدِ ویرایش‌ها",
                    "وقتی کسی فاکتور، دریافت وجه، هزینه، نوبت، پروژه، مشتری یا پیگیری را ویرایش یا حذف کند، مدیر در تب «کار پرسنل» می‌بیند چه چیزی از چه مقداری به چه مقداری تغییر کرده است. این اطلاعات از همین نسخه به بعد ثبت می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}

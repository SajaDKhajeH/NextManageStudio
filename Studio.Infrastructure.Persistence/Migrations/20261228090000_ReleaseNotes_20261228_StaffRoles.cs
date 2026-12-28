using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_StaffRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Feature, "پرسنل", "نقش‌های جدید رزرواسیون، پذیرش و انتخاب عکس",
                    "هر نفر می‌تواند این نقش‌ها را هم داشته باشد و در ستون همان نقش در تیم هر تایم پروژه انتخاب شود. این نقش‌ها، هلی‌شات، کرین و عکاس بیمارستان فقط پس از فعال‌سازی برای مجموعه نمایش داده می‌شوند؛ برای فعال‌سازی با پشتیبانی تماس بگیرید."),
                (ReleaseNoteCategory.Feature, "میز کار من", "میز کار تازه برای عکاس و فیلمبردار",
                    "عکاس و فیلمبردار پس از ورود، برنامهٔ هفتگی کارها و شیفت‌های سالن خود را همراه با نوبت‌های هر شیفت از شنبه تا جمعه می‌بینند، پیگیری‌های سپرده‌شده به خود را انجام می‌دهند و رمز و ورود دومرحله‌ای را تنظیم می‌کنند. مبلغ‌ها، شمارهٔ تماس خانواده و یادداشت‌های دفتر برای این دو نقش نمایش داده نمی‌شود و صفحه‌های دیگر سامانه هم در دسترس آن‌ها نیست."),
                (ReleaseNoteCategory.Improvement, "پرسنل", "ساده‌تر شدن نقش‌های پرسنل",
                    "نقش‌های سرپرست طراحی و سرپرست تدوین حذف شده‌اند و افراد با نقش طراح یا تدوینگر و همان دسترسی‌ها ادامه می‌دهند. بخش جداگانهٔ نقش‌های اجرایی هم برداشته شد و اطلاعات آن به نقش‌های پرسنل منتقل شد. منشی برای تغییر نقش پرسنل به دسترسی «مدیریت پرسنل» نیاز دارد."),
                (ReleaseNoteCategory.Improvement, "پروژه‌ها", "تغییر وضعیت پروژه بدون پرسش اضافه",
                    "هنگام تغییر وضعیت پروژه دیگر پرسیده نمی‌شود چه کسی کار را انجام داده است. اگر یک نفر در یک تایم چند نقش داشته باشد، برای آن تایم فقط یک پیامک می‌گیرد."),
                (ReleaseNoteCategory.Fix, "پروژه‌ها", "حفظ تیم و دستمزد هنگام ذخیرهٔ پروژه",
                    "با ذخیرهٔ پروژه یا ویرایش نوبت، نام و دستمزد فردی که غیرفعال شده یا نقش او نمایش داده نمی‌شود دیگر از تیم تایم پاک نمی‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

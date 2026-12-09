using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261209 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.Add(migrationBuilder, new DateTime(2026, 12, 9),
                (ReleaseNoteCategory.Feature, "تازه‌ها", "صفحه تازه‌های سامانه",
                    "تغییرات و امکانات جدید سامانه را در صفحه «تازه‌ها» ببینید."),
                (ReleaseNoteCategory.Feature, "داشبورد", "تعداد نوبت‌های سالن",
                    "تعداد نوبت‌های روز و هفتهٔ سالن انتخاب‌شده در داشبورد نمایش داده می‌شود."),
                (ReleaseNoteCategory.Improvement, "کالاها", "طراحی تازه مدیریت کالا",
                    "صفحه مدیریت کالا با ظاهری مرتب‌تر و جستجو و فیلتر بازطراحی شد."),
                (ReleaseNoteCategory.Improvement, "عمومی", "بهبود نمایش جدول‌ها",
                    "جدول‌های صفحه‌های مختلف خواناتر و پیمایش آن‌ها راحت‌تر شد."),
                (ReleaseNoteCategory.Improvement, "تنظیمات", "پیش‌فرض‌های جداگانه برای بیعانه و بدهی",
                    "تب، نوع پرداخت و صندوق پیش‌فرض را برای بیعانه و تسویه بدهی جدا تعیین کنید."),
                (ReleaseNoteCategory.Feature, "داشبورد", "ثبت پروژه از روی نوبت‌ها",
                    "می‌توانید برای نوبت‌های یک روز به‌صورت گروهی پروژه بسازید، یا نوبت را به پروژهٔ موجود همان مشتری اضافه کنید."),
                (ReleaseNoteCategory.Feature, "داشبورد", "نمایش نوبت‌های کنسل‌شده",
                    "نوبت‌های کنسل‌شده در بخشی جداگانه در داشبورد دیده می‌شوند."),
                (ReleaseNoteCategory.Feature, "نوبت‌دهی", "طریقه نوبت‌گیری و حداقل تعداد عکس",
                    "این دو گزینه به ثبت نوبت و تنظیمات اضافه شدند."),
                (ReleaseNoteCategory.Improvement, "ثبت پروژه", "مدت زمان هر تایم پروژه",
                    "در هر تایم پروژه «مدت زمان» ثبت می‌شود و جای «هزینه اجاره لوکیشن» را گرفته است."),
                (ReleaseNoteCategory.Improvement, "ثبت پروژه", "ظاهر مرتب‌تر و خطاهای واضح‌تر",
                    "فرم پروژه خواناتر شده، دکمه ذخیره همیشه در دسترس است و هنگام خطا مستقیم به همان فیلد می‌روید."),
                (ReleaseNoteCategory.Feature, "ثبت پروژه", "حفظ اطلاعات ذخیره‌نشده",
                    "اگر صفحه ناخواسته بسته یا تازه شود، می‌توانید اطلاعات واردشده را بازیابی کنید."),
                (ReleaseNoteCategory.Improvement, "تنظیمات", "مرتب‌سازی با کشیدن و رها کردن",
                    "ترتیب تیم اجرایی و فرم‌های اطلاعات را با کشیدن تغییر دهید. دکمه ذخیره پایین صفحه نمایش داده می‌شود."),
                (ReleaseNoteCategory.Improvement, "مدیریت پروژه‌ها", "سرعت بیشتر در نمایش پروژه‌ها",
                    "لیست پروژه‌ها و تابلوهای طراحی و تدوین سریع‌تر باز می‌شوند."),
                (ReleaseNoteCategory.Fix, "مدیریت پروژه‌ها", "اصلاح فیلتر تاریخ و بدون مسئول",
                    "فیلتر بازهٔ تاریخ و فیلتر پروژه‌های بدون مسئول اکنون درست کار می‌کنند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

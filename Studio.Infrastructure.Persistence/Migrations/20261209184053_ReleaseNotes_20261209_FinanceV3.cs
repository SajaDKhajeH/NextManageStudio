using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261209_FinanceV3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 9),
                (ReleaseNoteCategory.Feature, "مالی", "وضعیت مالی هر فاکتور و هر پروژه",
                    "مانده‌ی هر فاکتور و هر پروژه جداگانه دیده می‌شود و کارت پروژه فقط بدهی یا پیش‌پرداخت همان پروژه را نشان می‌دهد."),
                (ReleaseNoteCategory.Feature, "دریافت وجه", "مشخص کردن «بابت» پرداخت",
                    "هنگام دریافت وجه، تقسیم مبلغ بین فاکتورها از قدیمی‌ترین نمایش داده می‌شود و برای مبلغ اضافه، پروژه‌ی دیگر یا اعتبار آزاد را انتخاب می‌کنید."),
                (ReleaseNoteCategory.Feature, "مالی", "اعتبار آزاد و پیش‌پرداخت مشتری",
                    "بیعانه و اضافه‌پرداخت‌ها به‌عنوان اعتبار مشتری نگه داشته می‌شوند و هنگام ثبت فاکتور یا از وضعیت مالی پروژه قابل استفاده‌اند."),
                (ReleaseNoteCategory.Feature, "مشتریان", "وضعیت مالی و دفتر حساب مشتری",
                    "از لیست مشتریان، خلاصه‌ی مالی، وضعیت هر پروژه و دفتر حساب مشتری را ببینید و اعتبار آزاد را به مشتری برگردانید."),
                (ReleaseNoteCategory.Improvement, "مالی", "ابطال پرداخت به‌جای حذف",
                    "پرداخت اشتباه با ذکر دلیل باطل می‌شود؛ ردیف آن در سوابق می‌ماند و مانده‌ها دوباره محاسبه می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

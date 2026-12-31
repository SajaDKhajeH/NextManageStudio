using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Application.Features.Help.Faq;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>Questions about the flows. A platform admin edits them from here on; one that already exists is left alone.</summary>
    public partial class FaqFlows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            Add(migrationBuilder, 6, "چطور کاری کنم وضعیت پروژه خودش عوض شود؟",
                "در صفحهٔ «روندها» یکی از نمونه‌ها را باز کنید یا «روند جدید» را بزنید:\n۱. در «وقتی» بگویید چه اتفاقی بیفتد؛ مثلاً همهٔ کارهای پروژه به مرحلهٔ آخر برسد.\n۲. در «آن‌وقت» «تغییر وضعیت پروژه» را روشن و وضعیت را انتخاب کنید.\n۳. روند را روشن و ذخیره کنید.\nاگر کارت به مرحلهٔ قبل برگردد، وضعیت پروژه هم خودش برمی‌گردد.",
                "روند، گردش کار، اتوماسیون، خودکار، تغییر خودکار وضعیت، مرحله آخر", true, new("روندها", "Flows.aspx?show=fl-samples"));
            Add(migrationBuilder, 3, "چطور بعد از پرداخت بیعانه، پروژه خودش ساخته شود؟",
                "در صفحهٔ «روندها» نمونهٔ «ساخت پروژه بعد از بیعانه» را باز کنید، اگر می‌خواهید حداقل مبلغ بیعانه را بنویسید و روند را روشن کنید.\nاز آن به بعد هر نوبتی که بیعانه‌اش به آن مبلغ برسد پروژه پیدا می‌کند و بیعانه به پروژه وصل می‌شود. نوبتی که از قبل پروژه دارد، پروژهٔ دوم نمی‌گیرد.\nسالن نوبت باید مشخص باشد؛ وگرنه پروژه ساخته نمی‌شود و دلیلش در تاریخچه می‌آید.",
                "ساخت خودکار پروژه، بیعانه، نوبت، پیش پرداخت، روند", false, new("روندها", "Flows.aspx?show=fl-samples"));
            Add(migrationBuilder, 7, "چطور وقتی کار به یک مرحله رسید به مشتری پیامک برود؟",
                "این پیامک در صفحهٔ «روندها» تنظیم می‌شود. نمونهٔ «خبر به مشتری در یک مرحله» را باز کنید، مرحله را انتخاب کنید، متن را بنویسید و روند را روشن کنید.\nپیامک حدود ۱۰ دقیقه بعد می‌رود تا اگر کارت اشتباه جابه‌جا شده بود، فرصت برگرداندن آن باشد. پیامک‌هایی که قبلاً برای مراحل روشن کرده بودید همان‌جا هستند.",
                "پیامک مراحل، پیامک آماده شدن عکس، اطلاع رسانی به مشتری، روند، مرحله", false, new("روندها", "Flows.aspx?show=fl-samples"));
            Add(migrationBuilder, 6, "چرا روندی که ساخته‌ام اجرا نشد؟",
                "در صفحهٔ «روندها» این‌ها را ببینید:\n• روند روشن باشد و کنارش هشدار قرمزی نباشد.\n• شرط‌های «اگر» (نوع پروژه و وضعیت فعلی) با آن پروژه جور باشد.\n• اتفاق بعد از روشن کردن روند افتاده باشد؛ روند دربارهٔ پروژه‌های قبلی کاری نمی‌کند.\nدر برگهٔ «تاریخچه» می‌بینید روند برای کدام پروژه اجرا شده و اگر کاری انجام نشده، دلیلش چه بوده است.",
                "کار نکردن روند، خطای روند، تاریخچه، پیامک نرفت، وضعیت عوض نشد", false, new("تاریخچهٔ روندها", "Flows.aspx?show=fl-history"));
        }

        private static void Add(MigrationBuilder migrationBuilder, int category, string question, string answer, string keywords, bool popular, FaqLink link)
        {
            static string Text(string value) => "N'" + value.Replace("'", "''") + "'";
            migrationBuilder.Sql($"""
                INSERT INTO base.FaqItem (CategoryId, Question, Answer, Keywords, LinksJson, IsPopular, IsActive, SortOrder, UpdatedUtc)
                SELECT c.Id, {Text(question)}, {Text(answer)}, {Text(keywords)}, {Text(FaqRules.LinksJson([link]))}, {(popular ? 1 : 0)}, 1,
                       ISNULL((SELECT MAX(i.SortOrder) FROM base.FaqItem i WHERE i.CategoryId = c.Id), 0) + 1, '2026-12-31'
                FROM base.FaqCategory c
                WHERE c.Id = {category} AND NOT EXISTS (SELECT 1 FROM base.FaqItem i WHERE i.Question = {Text(question)});
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}

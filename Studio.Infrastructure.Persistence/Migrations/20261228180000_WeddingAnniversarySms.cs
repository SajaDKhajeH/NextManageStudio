using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The wedding anniversary greeting for every existing studio (switched off, after the parents' birthdays in the list), and
    /// the occasion key that keeps a greeting from being sent twice. The "days before" value of the children's greetings was
    /// seeded as 10 but never used; it now moves the sending day and starts at 5 everywhere (product decision). Their on/off state
    /// and texts stay as each studio set them; only the untouched default birthday text, which says "today", is reworded.
    /// </summary>
    public partial class WeddingAnniversarySms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OccasionKey",
                schema: "base",
                table: "Notification",
                type: "varchar(40)",
                unicode: false,
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notification_TenantId_OccasionKey",
                schema: "base",
                table: "Notification",
                columns: new[] { "TenantId", "OccasionKey" },
                filter: "[OccasionKey] IS NOT NULL");

            migrationBuilder.Sql(@"
UPDATE base.NotificationTemplate SET SendDaysToEvent = 5 WHERE [Key] LIKE 'Mahgard[_]%';

UPDATE base.NotificationTemplate
SET TemplateText = REPLACE(TemplateText, N'امروز یه روز خاصه، چون تولد فرشته', N'یه روز خاص نزدیکه، چون تولد فرشته')
WHERE [Key] = 'Mahgard_Year' AND TemplateText = N'خانواده‌ی عزیز {{عنوان خانواده}}! 🎉👶 امروز یه روز خاصه، چون تولد فرشته‌ی کوچولوی شما، {{نام فرزند}} عزیزه! 🎂🎈  چقدر زود گذشت! یه سال دیگه پر از خنده‌های دلبرانه، اولین کلمات، اولین قدم‌ها و کلی خاطره قشنگ. 💕 ما هم خوشحالیم که می‌تونیم این لحظه‌های شیرین رو براتون ثبت کنیم. 📸✨  تولد این کوچولوی دوست‌داشتنی مبارک! 🥳🎁';

DECLARE @After TABLE (TenantId INT PRIMARY KEY, Priority INT, CreatedById BIGINT);
INSERT INTO @After (TenantId, Priority, CreatedById)
SELECT t.Id, ISNULL((SELECT MAX(n.Priority) FROM base.NotificationTemplate n
                     WHERE n.TenantId = t.Id AND n.Deleted = 0 AND n.[Key] = 'MotherBirthDate'), 0),
       (SELECT TOP 1 n.CreatedById FROM base.NotificationTemplate n WHERE n.TenantId = t.Id ORDER BY n.Id)
FROM base.Tenant t
WHERE EXISTS (SELECT 1 FROM base.NotificationTemplate n WHERE n.TenantId = t.Id)
  AND NOT EXISTS (SELECT 1 FROM base.NotificationTemplate n WHERE n.TenantId = t.Id AND n.[Key] = 'WeddingAnniversary');

UPDATE n SET n.Priority = n.Priority + 1
FROM base.NotificationTemplate n JOIN @After a ON a.TenantId = n.TenantId
WHERE n.Priority > a.Priority;

INSERT INTO base.NotificationTemplate
    (TenantId, [Key], Title, Keywords, DescForUser, TemplateText, Priority, Active, SendSms, SendEmail, IsBaseTemplate,
     SendToFather, SendToMother, SendDaysToEvent, SendHoursToEvent, CreatedById, CreationTime, Deleted)
SELECT a.TenantId, 'WeddingAnniversary', N'سالگرد ازدواج', N'{{عنوان خانواده}}-{{نام مرد}}-{{نام بانو}}',
       N'در صورتی که تاریخ ازدواج خانواده مشخص باشد هر سال برای سالگرد ازدواج پیامک تبریک ارسال می شود.',
       N'{{عنوان خانواده}} عزیز، سالگرد ازدواجتان پیشاپیش مبارک! 💍 برایتان سال‌هایی پر از عشق و لبخند آرزو داریم.',
       a.Priority + 1, 0, 1, 0, 1, 1, 1, 5, 0, a.CreatedById, GETDATE(), 0
FROM @After a;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The template rows stay: sent notifications may refer to them, and older code ignores the key.
            migrationBuilder.DropIndex(
                name: "IX_Notification_TenantId_OccasionKey",
                schema: "base",
                table: "Notification");

            migrationBuilder.DropColumn(
                name: "OccasionKey",
                schema: "base",
                table: "Notification");
        }
    }
}

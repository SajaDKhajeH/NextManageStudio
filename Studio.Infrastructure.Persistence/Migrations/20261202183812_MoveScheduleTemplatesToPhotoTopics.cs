using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Appointment SMS settings now live per photo topic (<c>ProjectTypeNotificationTemplate</c>, keyed by
    /// Schedule.PhotoTopicId). For every tenant and every photo topic (Item, category ProjectType = 80) this copies the
    /// tenant's effective global template of each per-topic key — text, recipients and its <b>current</b> Active
    /// state — into a per-topic row, unless the topic already has its own row (existing customisations are kept).
    /// The global templates of those keys are then switched off, so only the per-topic setting decides.
    /// The global rows stay (TemplateId FK, SendSms, default reminder hours). Down restores the previous state from
    /// a backup table written by Up.
    /// </summary>
    public partial class MoveScheduleTemplatesToPhotoTopics : Migration
    {
        // Must match PerProjectTypeTemplateKeys.All.
        private const string Keys =
            "'ScheduleReminder','AfterReservSchedule','DepositPaymentReminder','DepositPaymentExpired'," +
            "'SchedulePayUrl','ScheduleTimeChanged','ScheduleFinalized'";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
CREATE TABLE base.__ScheduleTemplateMove_Backup
(
    Kind char(1) NOT NULL,      -- 'G' = global template whose Active was changed, 'O' = per-topic row inserted here
    RowId bigint NOT NULL,
    OldActive bit NULL
);

DECLARE @Inserted TABLE (Id bigint);

WITH effective AS
(
    -- Same choice as the resolver: lowest Priority, then lowest Id.
    SELECT t.*, ROW_NUMBER() OVER (PARTITION BY t.TenantId, t.[Key] ORDER BY t.Priority, t.Id) AS rn
    FROM base.NotificationTemplate t
    WHERE t.Deleted = 0 AND t.[Key] IN ({Keys})
)
INSERT INTO base.ProjectTypeNotificationTemplate
    (ProjectTypeId, [Key], TemplateText, Active, SendToMother, SendToFather, SendHoursToEvent,
     CreationTime, CreatedById, TenantId, Deleted)
OUTPUT inserted.Id INTO @Inserted
SELECT i.Id, g.[Key], ISNULL(g.TemplateText, N''), g.Active, g.SendToMother, g.SendToFather,
       NULL,                    -- reminder hours: inherit the global value
       GETDATE(), 1, i.TenantId, 0
FROM effective g
JOIN base.Item i ON i.TenantId = g.TenantId AND i.CategoryId = 80 AND i.Deleted = 0
WHERE g.rn = 1
  AND NOT EXISTS (SELECT 1 FROM base.ProjectTypeNotificationTemplate p
                  WHERE p.TenantId = i.TenantId AND p.ProjectTypeId = i.Id AND p.[Key] = g.[Key] AND p.Deleted = 0);

INSERT INTO base.__ScheduleTemplateMove_Backup (Kind, RowId, OldActive)
SELECT 'O', Id, NULL FROM @Inserted;

-- Switch the globals off only where the tenant now has per-topic rows for that key
-- (a tenant without photo topics keeps its globals untouched).
UPDATE t SET t.Active = 0
OUTPUT 'G', inserted.Id, deleted.Active INTO base.__ScheduleTemplateMove_Backup (Kind, RowId, OldActive)
FROM base.NotificationTemplate t
WHERE t.Deleted = 0 AND t.Active = 1 AND t.[Key] IN ({Keys})
  AND EXISTS (SELECT 1 FROM base.ProjectTypeNotificationTemplate p
              WHERE p.TenantId = t.TenantId AND p.[Key] = t.[Key] AND p.Deleted = 0);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID('base.__ScheduleTemplateMove_Backup') IS NOT NULL
BEGIN
    UPDATE t SET t.Active = b.OldActive
    FROM base.NotificationTemplate t
    JOIN base.__ScheduleTemplateMove_Backup b ON b.Kind = 'G' AND b.RowId = t.Id;

    DELETE p
    FROM base.ProjectTypeNotificationTemplate p
    JOIN base.__ScheduleTemplateMove_Backup b ON b.Kind = 'O' AND b.RowId = p.Id;

    DROP TABLE base.__ScheduleTemplateMove_Backup;
END
");
        }
    }
}

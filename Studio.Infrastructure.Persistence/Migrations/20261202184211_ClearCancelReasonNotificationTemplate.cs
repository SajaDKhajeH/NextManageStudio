using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Cancel reasons (Item category ScheduleCancelationReason = 100) no longer carry their own notification template:
    /// clearing the link hides the notification-config key for this type in Basic Data.
    /// Down restores the previous links from a backup table written by Up.
    /// </summary>
    public partial class ClearCancelReasonNotificationTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
SELECT Id AS ItemId, NotificationTemplateId
INTO base.__CancelReasonTemplate_Backup
FROM base.Item
WHERE CategoryId = 100 AND NotificationTemplateId IS NOT NULL;

UPDATE base.Item SET NotificationTemplateId = NULL WHERE CategoryId = 100;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID('base.__CancelReasonTemplate_Backup') IS NOT NULL
BEGIN
    UPDATE i SET i.NotificationTemplateId = b.NotificationTemplateId
    FROM base.Item i JOIN base.__CancelReasonTemplate_Backup b ON b.ItemId = i.Id;
    DROP TABLE base.__CancelReasonTemplate_Backup;
END
");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Staff roles, stage 1: the columns IsTeamColumn / Active, the four new roles, activation per studio (a role a studio
    /// already uses is activated) and the supervisors turned into Designer / Editor. Every step may run again; nobody's
    /// role, team row or fee is deleted.
    /// </summary>
    public partial class StaffRolesV2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('base.Role', 'Active') IS NULL
                    ALTER TABLE base.Role ADD Active bit NOT NULL CONSTRAINT DF_Role_Active DEFAULT 1;
                IF COL_LENGTH('base.Role', 'IsTeamColumn') IS NULL
                    ALTER TABLE base.Role ADD IsTeamColumn bit NOT NULL CONSTRAINT DF_Role_IsTeamColumn DEFAULT 0;
                """);

            migrationBuilder.Sql("""
                INSERT INTO base.Role (Id, Name, Title, Active, IsTeamColumn)
                SELECT v.Id, v.Name, v.Title, 1, v.IsTeamColumn
                FROM (VALUES (6, 'PhotographerInHospital', N'عکاس بیمارستان', 0), (12, 'Reservation', N'رزرواسیون', 1),
                             (13, 'Reception', N'پذیرش', 1), (14, 'PhotoSelection', N'انتخاب عکس', 1)) v (Id, Name, Title, IsTeamColumn)
                WHERE NOT EXISTS (SELECT 1 FROM base.Role r WHERE r.Id = v.Id);

                UPDATE base.Role SET IsTeamColumn = 1 WHERE Id IN (4, 5, 8, 10, 11, 12, 13, 14);
                UPDATE base.Role SET Active = 0 WHERE Id IN (2, 9);
                """);

            migrationBuilder.Sql("""
                INSERT INTO base.TenantFeature (TenantId, [Key], Enabled, UpdatedAtUtc)
                SELECT DISTINCT ur.TenantId, 'role.' + LOWER(r.Name), 1, SYSUTCDATETIME()
                FROM base.UserRole ur JOIN base.Role r ON r.Id = ur.RoleId
                WHERE ur.RoleId IN (6, 10, 11) -- revoked ones too: their team rows need the column
                  AND NOT EXISTS (SELECT 1 FROM base.TenantFeature f WHERE f.TenantId = ur.TenantId AND f.[Key] = 'role.' + LOWER(r.Name));
                """);

            migrationBuilder.Sql(SupervisorConversion);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The converted people stay converted: which of their rows came from a supervisor is not recorded.
            migrationBuilder.Sql("""
                IF OBJECT_ID('base.DF_Role_IsTeamColumn') IS NOT NULL ALTER TABLE base.Role DROP CONSTRAINT DF_Role_IsTeamColumn;
                IF OBJECT_ID('base.DF_Role_Active') IS NOT NULL ALTER TABLE base.Role DROP CONSTRAINT DF_Role_Active;
                ALTER TABLE base.Role DROP COLUMN IsTeamColumn, Active;
                """);
        }

        /// <summary>
        /// DesignSupervisor (2) → Designer (3), EditorSupervisor (9) → Editor (7). An active supervisor brings their page and
        /// step permissions along (the wider of the two wins); a revoked one only hands over the history.
        /// </summary>
        internal const string SupervisorConversion = """
            DECLARE @map TABLE (OldId bigint PRIMARY KEY, NewId bigint NULL, TenantId int, UserId bigint, NewRole tinyint, WasActive bit);
            INSERT INTO @map (OldId, TenantId, UserId, NewRole, WasActive)
            SELECT Id, TenantId, UserId, CASE RoleId WHEN 2 THEN 3 ELSE 7 END, Active
            FROM base.UserRole WHERE RoleId IN (2, 9) AND Deleted = 0;

            INSERT INTO base.UserRole (RoleId, UserId, Active, CreationTime, CreatedById, TenantId, Deleted)
            SELECT s.RoleId, s.UserId, 0, GETDATE(), s.CreatedById, s.TenantId, 0
            FROM (SELECT m.NewRole AS RoleId, m.UserId, m.TenantId, MIN(o.CreatedById) AS CreatedById
                  FROM @map m JOIN base.UserRole o ON o.Id = m.OldId GROUP BY m.NewRole, m.UserId, m.TenantId) s
            WHERE NOT EXISTS (SELECT 1 FROM base.UserRole u WHERE u.UserId = s.UserId AND u.RoleId = s.RoleId
                              AND u.TenantId = s.TenantId AND u.Deleted = 0);

            UPDATE m SET NewId = n.Id
            FROM @map m CROSS APPLY (SELECT TOP 1 u.Id FROM base.UserRole u
                WHERE u.UserId = m.UserId AND u.RoleId = m.NewRole AND u.TenantId = m.TenantId AND u.Deleted = 0
                ORDER BY u.Active DESC, u.Id) n;

            INSERT INTO base.Permission (TenantId, PageId, UserRoleId, CreationTime, CreatedById)
            SELECT p.TenantId, p.PageId, m.NewId, GETDATE(), MIN(p.CreatedById)
            FROM base.Permission p JOIN @map m ON m.OldId = p.UserRoleId AND m.WasActive = 1
            WHERE NOT EXISTS (SELECT 1 FROM base.Permission x WHERE x.UserRoleId = m.NewId AND x.PageId = p.PageId)
            GROUP BY p.TenantId, p.PageId, m.NewId;

            UPDATE n SET CanView = n.CanView | o.CanView, CanGoNext = n.CanGoNext | o.CanGoNext, CanGoPre = n.CanGoPre | o.CanGoPre,
                DiscountPercent = CASE WHEN o.DiscountPercent > ISNULL(n.DiscountPercent, 0) THEN o.DiscountPercent ELSE n.DiscountPercent END
            FROM base.DataPermission n
            JOIN @map m ON m.NewId = n.UserRoleId AND m.WasActive = 1
            JOIN base.DataPermission o ON o.UserRoleId = m.OldId AND o.Category = n.Category AND o.RowId = n.RowId AND o.Deleted = 0
            WHERE n.Deleted = 0;

            -- No row means "visible". A row that hides something is only copied to a role the person did not already use.
            INSERT INTO base.DataPermission (RowId, Category, UserRoleId, CanView, CanGoNext, CanGoPre, DiscountPercent,
                CreationTime, CreatedById, TenantId, Deleted)
            SELECT o.RowId, o.Category, m.NewId, MAX(CAST(o.CanView AS int)), MAX(CAST(o.CanGoNext AS int)), MAX(CAST(o.CanGoPre AS int)),
                MAX(o.DiscountPercent), GETDATE(), MIN(o.CreatedById), o.TenantId, 0
            FROM base.DataPermission o
            JOIN @map m ON m.OldId = o.UserRoleId AND m.WasActive = 1
            JOIN base.UserRole u ON u.Id = m.NewId
            WHERE o.Deleted = 0 AND (o.CanView = 1 OR u.Active = 0)
              AND NOT EXISTS (SELECT 1 FROM base.DataPermission x WHERE x.UserRoleId = m.NewId AND x.Category = o.Category
                              AND x.RowId = o.RowId AND x.Deleted = 0)
            GROUP BY o.RowId, o.Category, m.NewId, o.TenantId;

            -- A shift lists a person once per role.
            DELETE s FROM base.StudioWorkShiftStaff s JOIN @map m ON m.OldId = s.StaffUserRoleId
            WHERE EXISTS (SELECT 1 FROM base.StudioWorkShiftStaff x WHERE x.StudioWorkShiftId = s.StudioWorkShiftId AND x.StaffUserRoleId = m.NewId);
            UPDATE s SET StaffUserRoleId = m.NewId FROM base.StudioWorkShiftStaff s JOIN @map m ON m.OldId = s.StaffUserRoleId;

            -- A project time does too: the supervisor row's fee moves to the plain one (only within the same currency unit).
            DECLARE @twice TABLE (OldRow bigint PRIMARY KEY, NewRow bigint, Fee decimal(38, 4));
            INSERT INTO @twice (OldRow, NewRow, Fee)
            SELECT s.Id, x.Id, s.Cost_Amount
            FROM base.ProjectStaff s JOIN @map m ON m.OldId = s.StaffUserRoleId
            CROSS APPLY (SELECT TOP 1 p.Id FROM base.ProjectStaff p WHERE p.ProjectTimeId = s.ProjectTimeId
                AND p.StaffUserRoleId = m.NewId AND p.Deleted = 0 AND p.Cost_IsToman = s.Cost_IsToman ORDER BY p.Id) x
            WHERE s.Deleted = 0;
            UPDATE p SET Cost_Amount = p.Cost_Amount + t.Fee
            FROM base.ProjectStaff p JOIN (SELECT NewRow, SUM(Fee) AS Fee FROM @twice GROUP BY NewRow) t ON t.NewRow = p.Id WHERE t.Fee <> 0;
            UPDATE s SET Deleted = 1, DeletedTime = GETDATE() FROM base.ProjectStaff s JOIN @twice t ON t.OldRow = s.Id;
            UPDATE s SET StaffUserRoleId = m.NewId FROM base.ProjectStaff s JOIN @map m ON m.OldId = s.StaffUserRoleId;

            UPDATE u SET Active = 1 FROM base.UserRole u JOIN @map m ON m.NewId = u.Id AND m.WasActive = 1 WHERE u.Active = 0;
            UPDATE u SET Active = 0 FROM base.UserRole u JOIN @map m ON m.OldId = u.Id WHERE u.Active = 1;
            """;
    }
}

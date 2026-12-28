using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Execution roles are retired. Reservation, reception and photo selection become the staff roles of the same name:
    /// eligibility turns into the role, an assignment into a team row without a fee. The old tables keep every row, custom
    /// roles stay readable there, and no SMS is queued. May run again.
    /// </summary>
    public partial class ExecutionRolesToStaffRoles : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Conversion);
            // The performance report only has the past; it stays readable by its address.
            migrationBuilder.Sql("UPDATE base.Page SET ShowOnMenu = 0 WHERE Id = 41;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("UPDATE base.Page SET ShowOnMenu = 1 WHERE Id = 41;");

        internal const string Conversion = """
            DECLARE @role TABLE (ExecutionRoleId bigint PRIMARY KEY, TenantId int, RoleId tinyint);
            INSERT INTO @role (ExecutionRoleId, TenantId, RoleId)
            SELECT Id, TenantId, CASE SystemKey WHEN 'reservation' THEN 12 WHEN 'reception' THEN 13 ELSE 14 END
            FROM base.ExecutionRole WHERE SystemKey IN ('reservation', 'reception', 'photo-selection');

            -- Whoever may do the work gets the role; whoever only did it once gets it revoked, so that the row has an owner.
            INSERT INTO base.UserRole (RoleId, UserId, Active, CreationTime, CreatedById, TenantId, Deleted)
            SELECT p.RoleId, p.UserId, MAX(p.Eligible), GETDATE(), MIN(p.CreatedById), p.TenantId, 0
            FROM (SELECT r.RoleId, e.UserId, 1 AS Eligible, e.CreatedById, r.TenantId
                  FROM base.ExecutionRoleEligibility e JOIN @role r ON r.ExecutionRoleId = e.ExecutionRoleId
                  UNION ALL
                  SELECT r.RoleId, a.UserId, 0, a.CreatedById, r.TenantId
                  FROM base.ExecutionAssignment a JOIN @role r ON r.ExecutionRoleId = a.ExecutionRoleId) p
            WHERE NOT EXISTS (SELECT 1 FROM base.UserRole u WHERE u.UserId = p.UserId AND u.RoleId = p.RoleId
                              AND u.TenantId = p.TenantId AND u.Deleted = 0)
            GROUP BY p.RoleId, p.UserId, p.TenantId;

            INSERT INTO base.TenantFeature (TenantId, [Key], Enabled, UpdatedAtUtc)
            SELECT DISTINCT u.TenantId, 'role.' + LOWER(b.Name), 1, SYSUTCDATETIME()
            FROM base.UserRole u JOIN base.Role b ON b.Id = u.RoleId
            WHERE u.RoleId IN (12, 13, 14) AND u.Deleted = 0
              AND NOT EXISTS (SELECT 1 FROM base.TenantFeature f WHERE f.TenantId = u.TenantId AND f.[Key] = 'role.' + LOWER(b.Name));

            INSERT INTO base.ProjectStaff (ProjectTimeId, StaffUserRoleId, Cost_Amount, Cost_IsToman, CreationTime, CreatedById, TenantId, Deleted)
            SELECT DISTINCT a.ProjectTimeId, u.Id, 0,
                CASE WHEN EXISTS (SELECT 1 FROM base.Setting s WHERE s.TenantId = r.TenantId AND s.[Key] = 'IsToman' AND s.Value = '1') THEN 1 ELSE 0 END,
                a.CreationTime, a.CreatedById, r.TenantId, 0
            FROM base.ExecutionAssignment a JOIN @role r ON r.ExecutionRoleId = a.ExecutionRoleId
            CROSS APPLY (SELECT TOP 1 x.Id FROM base.UserRole x WHERE x.UserId = a.UserId AND x.RoleId = r.RoleId
                AND x.TenantId = r.TenantId AND x.Deleted = 0 ORDER BY x.Active DESC, x.Id) u
            WHERE NOT EXISTS (SELECT 1 FROM base.ProjectStaff s JOIN base.UserRole y ON y.Id = s.StaffUserRoleId
                WHERE s.ProjectTimeId = a.ProjectTimeId AND y.UserId = a.UserId AND y.RoleId = r.RoleId);
            """;
    }
}

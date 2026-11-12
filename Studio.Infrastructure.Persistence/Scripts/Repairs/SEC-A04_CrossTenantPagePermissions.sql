/*
  SEC-A04 repair — page permissions whose tenant differs from their user-role's tenant.

  Cause: CreatePermission did not check that UserRoleId belonged to the caller's tenant, and Permission had no tenant
  filter, so a staff user of tenant A could add rows (TenantId = A) to a user-role of tenant B; tenant B's menu then
  showed those pages. Since SEC-A04 such rows are invisible to tenant B (tenant filter) and cannot be created any more,
  but they still exist and should be removed.

  Usage: run as-is (@Apply = 0) to list them; set @Apply = 1 to delete them in one transaction. Re-running is safe.
  Run in SSMS or `sqlcmd -I -f 65001`.
*/
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Apply bit = 0;

SELECT p.Id AS PermissionId, p.TenantId AS PermissionTenantId, ur.TenantId AS UserRoleTenantId,
       p.UserRoleId, ur.UserId, p.PageId, pg.Name AS PageName, p.CreatedById, p.CreationTime
FROM base.Permission AS p
INNER JOIN base.UserRole AS ur ON ur.Id = p.UserRoleId
LEFT JOIN base.Page AS pg ON pg.Id = p.PageId
WHERE p.TenantId <> ur.TenantId
ORDER BY ur.TenantId, p.UserRoleId, p.PageId;

IF @Apply = 1
BEGIN
    BEGIN TRANSACTION;

    DELETE p
    OUTPUT deleted.Id AS DeletedPermissionId, deleted.TenantId, deleted.UserRoleId, deleted.PageId
    FROM base.Permission AS p
    INNER JOIN base.UserRole AS ur ON ur.Id = p.UserRoleId
    WHERE p.TenantId <> ur.TenantId;

    COMMIT TRANSACTION;
END

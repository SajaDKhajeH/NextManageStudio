/*
  SEC-A07 report — staff accounts that still have a legacy plaintext password (read-only).

  Before SEC-A07 every new tenant was seeded with admin/1 and m/1. Passwords that were never changed since CRIT-10
  are still stored in plaintext (they are re-hashed on the next successful login) and are listed here, the default
  "1" first. Ask each tenant to change these passwords, or reset them from Personnel.aspx.

  Not detectable here: accounts created after CRIT-10 whose PBKDF2 hash was made from "1" (salted hashes cannot be
  compared in SQL). Treat every tenant created before SEC-A07 as suspect and have its "admin" / "m" users change
  their password.

  Run in SSMS or `sqlcmd -I -f 65001`.
*/
SET NOCOUNT ON;

SELECT p.TenantId, t.BusinessName, p.Id AS UserId, p.UserName, p.FirstName, p.LastName, p.Active,
       CASE WHEN p.[Password] = '1' THEN N'default "1"' ELSE N'plaintext (legacy)' END AS Finding
FROM base.Person AS p
LEFT JOIN base.Tenant AS t ON t.Id = p.TenantId
WHERE p.UserName IS NOT NULL AND p.UserName <> ''
  AND p.Deleted = 0
  AND p.[Password] IS NOT NULL
  AND LEN(p.[Password]) < 60          -- PBKDF2 hashes (base64 of >= 49 bytes) are always longer
ORDER BY CASE WHEN p.[Password] = '1' THEN 0 ELSE 1 END, p.TenantId, p.UserName;

-- Seeded default accounts of tenants created before SEC-A07 (whatever their password is now):
SELECT p.TenantId, t.BusinessName, p.Id AS UserId, p.UserName, p.Active, p.ModifiedTime
FROM base.Person AS p
LEFT JOIN base.Tenant AS t ON t.Id = p.TenantId
WHERE p.UserName IN ('admin', 'm') AND p.Deleted = 0
ORDER BY p.TenantId, p.UserName;

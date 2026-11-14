-- PERSIST-05: run BEFORE the UniqueBusinessKeys migration. Every result set must be empty; resolve the rows it lists
-- (keep the right one, fix or delete the others) and re-run the migration. Read-only.
SET NOCOUNT ON;

SELECT 'Tenant.ApiKey' AS [Key], t.Id, t.DomainName, t.ApiKey
FROM base.Tenant t
WHERE t.ApiKey IN (SELECT ApiKey FROM base.Tenant GROUP BY ApiKey HAVING COUNT(*) > 1)
ORDER BY t.ApiKey, t.Id;

SELECT 'ShortUrl.Token' AS [Key], s.Id, s.TenantId, s.Token, s.CreationTime
FROM base.ShortUrl s
WHERE s.Token IN (SELECT Token FROM base.ShortUrl GROUP BY Token HAVING COUNT(*) > 1)
ORDER BY s.Token, s.Id;

SELECT 'Setting(TenantId,Key)' AS [Key], s.Id, s.TenantId, s.[Key], s.[Value]
FROM base.Setting s
JOIN (SELECT TenantId, [Key] FROM base.Setting GROUP BY TenantId, [Key] HAVING COUNT(*) > 1) d
  ON d.TenantId = s.TenantId AND d.[Key] = s.[Key]
ORDER BY s.TenantId, s.[Key], s.Id;

SELECT 'User(TenantId,UserName)' AS [Key], p.Id, p.TenantId, p.UserName, p.CreationTime
FROM base.Person p
JOIN (SELECT TenantId, UserName FROM base.Person
      WHERE Discriminator = N'User' AND Deleted = 0 AND UserName IS NOT NULL AND UserName <> N''
      GROUP BY TenantId, UserName HAVING COUNT(*) > 1) d
  ON d.TenantId = p.TenantId AND d.UserName = p.UserName
WHERE p.Discriminator = N'User' AND p.Deleted = 0
ORDER BY p.TenantId, p.UserName, p.Id;

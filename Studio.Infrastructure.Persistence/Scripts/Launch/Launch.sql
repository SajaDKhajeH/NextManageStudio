UPDATE i
SET i.NotificationTemplateId = nt.Id
FROM base.Item i
JOIN base.NotificationTemplate nt
    ON nt.TenantId = i.TenantId
   AND nt.[Key] = 'AlbumStepChange'
   AND nt.IsBaseTemplate = 1
WHERE i.CategoryId = 140
  AND i.NotificationTemplateId IS NULL;
  GO
UPDATE i
SET i.NotificationTemplateId = nt.Id
FROM base.Item i
JOIN base.NotificationTemplate nt
    ON nt.TenantId = i.TenantId
   AND nt.[Key] = 'EditorStepChange'
   AND nt.IsBaseTemplate = 1
WHERE i.CategoryId = 130
  AND i.NotificationTemplateId IS NULL;
  GO
UPDATE i
SET i.NotificationTemplateId = nt.Id
FROM base.Item i
JOIN base.NotificationTemplate nt
    ON nt.TenantId = i.TenantId
   AND nt.[Key] = 'DesignerStepChange'
   AND nt.IsBaseTemplate = 1
WHERE i.CategoryId = 120
  AND i.NotificationTemplateId IS NULL;
  GO
UPDATE i
SET i.NotificationTemplateId = nt.Id
FROM base.Item i
JOIN base.NotificationTemplate nt
    ON nt.TenantId = i.TenantId
   AND nt.[Key] = 'ProjectRules'
   AND nt.IsBaseTemplate = 1
WHERE i.CategoryId = 80
  AND i.NotificationTemplateId IS NULL;
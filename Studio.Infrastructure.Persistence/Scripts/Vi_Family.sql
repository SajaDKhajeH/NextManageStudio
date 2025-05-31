CREATE VIEW base.Vi_Family
AS
SELECT 
	f.Id,
	f.TenantId,
	f.Title,
	f.Active,
	f.CreationTime,
	f.CreatedById,
	f.DiscoveryMethodId,
	ISNULL(father.FirstName + ' ' + father.LastName,'-') FatherFullName,
	ISNULL(mother.FirstName + ' ' + mother.LastName,'-') MotherFullName,
	ISNULL(father.Mobile,'-') FatherMobile,
	ISNULL(mother.Mobile,'-') MotherMobile,
	creator.FirstName + ' ' + creator.LastName CreatorFullName
FROM base.Family f
LEFT JOIN base.Person father on father.Id = f.FatherId
LEFT JOIN base.Person mother on mother.Id = f.MotherId
INNER JOIN base.Person creator on creator.Id = f.CreatedById
WHERE f.Deleted = 0
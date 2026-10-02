/* ============================================================================
   StudioPrd data migration script
   Source (old schema, latest data):  StudioPrd_Backup (matches 20260416093606)
   Target (new schema):               StudioPrd        (matches 20261002151638)
   Run context:                       master  (cross-database queries)
   Scope:                             DML only, no DDL. Preserves existing rows.
   ============================================================================ */

SET NOCOUNT ON;

BEGIN TRY
BEGIN TRANSACTION;

/* ----------------------------------------------------------------------------
   STEP 1 — ONE ProjectTime ROW PER PROJECT  (per your Q1 base mapping)
     AlbumActive=1, VideosActive=1, PhotosActive=1, StaffsActive=1,
     EquipmentsActive=1,
     Time  = CAST(Project.CreationTime AS time),
     Date  = Project.StartDate,
     Cost_Amount = 0, Cost_IsToman = 1,
     LocationId = آتلیه item (CategoryId=60) of the project's tenant,
     HallId     = آتلیه item (CategoryId=65), ParentId = that LocationId.
     آتلیه Items are created when missing (per tenant).
     ProjectTime.Id is aligned to Project.Id via IDENTITY_INSERT so child rows
     can be wired to ProjectTimeId either by id or by ProjectId.
---------------------------------------------------------------------------- */

-- 1-a) Create missing Location آتلیه items (category 60), one per project tenant
INSERT INTO StudioPrd.base.Item (Title, CategoryId, Active, Priority, CustomerAgreement, ParentId, CreatedById, CreationTime, TenantId, Deleted)
SELECT N'آتلیه', 60, 1, 0, 0, NULL, MIN(p.CreatedById), GETDATE(), p.TenantId, 0
FROM StudioPrd_Backup.base.Project p
WHERE NOT EXISTS (
        SELECT 1 FROM StudioPrd.base.Item i
        WHERE i.CategoryId = 60 AND i.Title = N'آتلیه' AND i.TenantId = p.TenantId AND i.Deleted = 0)
GROUP BY p.TenantId;

-- 1-b) Create missing Hall آتلیه items (category 65, ParentId = آتلیه location), one per project tenant
INSERT INTO StudioPrd.base.Item (Title, CategoryId, Active, Priority, CustomerAgreement, ParentId, CreatedById, CreationTime, TenantId, Deleted)
SELECT N'آتلیه', 65, 1, 0, 0,
    (SELECT TOP 1 i.Id FROM StudioPrd.base.Item i
     WHERE i.CategoryId = 60 AND i.Title = N'آتلیه' AND i.TenantId = p.TenantId AND i.Deleted = 0
     ORDER BY i.Id),
    MIN(p.CreatedById), GETDATE(), p.TenantId, 0
FROM StudioPrd_Backup.base.Project p
WHERE NOT EXISTS (
        SELECT 1 FROM StudioPrd.base.Item i
        WHERE i.CategoryId = 65 AND i.Title = N'آتلیه' AND i.TenantId = p.TenantId AND i.Deleted = 0)
GROUP BY p.TenantId;

-- 1-c) Base ProjectTime row per project (Id == Project.Id)
SET IDENTITY_INSERT StudioPrd.base.ProjectTime ON;

INSERT INTO StudioPrd.base.ProjectTime (Id, ProjectId, Date, Time, LocationId, HallId,
    StaffsActive, PhotosActive, VideosActive, AlbumActive, EquipmentsActive,
    Cost_Amount, Cost_IsToman, CreatedById, CreationTime, TenantId, Deleted)
SELECT p.Id, p.Id, p.StartDate, CAST(p.CreationTime AS time),
    (SELECT TOP 1 i.Id FROM StudioPrd.base.Item i
     WHERE i.CategoryId = 60 AND i.Title = N'آتلیه' AND i.TenantId = p.TenantId AND i.Deleted = 0
     ORDER BY i.Id),
    (SELECT TOP 1 i.Id FROM StudioPrd.base.Item i
     WHERE i.CategoryId = 65 AND i.Title = N'آتلیه' AND i.TenantId = p.TenantId AND i.Deleted = 0
     ORDER BY i.Id),
    1, 1, 1, 1, 1,
    0, 1,
    p.CreatedById, p.CreationTime, p.TenantId, 0
FROM StudioPrd_Backup.base.Project p
WHERE NOT EXISTS (
    SELECT 1 FROM StudioPrd.base.ProjectTime pt
    WHERE pt.Id = p.Id AND pt.Deleted = 0);

SET IDENTITY_INSERT StudioPrd.base.ProjectTime OFF;

/* ----------------------------------------------------------------------------
   STEP 2 — ProjectAlbum row per project when AlbumDesignerId exists (your Q2)
   Runs only if the backup column exists (STUDIO_DB at 20260416093606 may omit it).
---------------------------------------------------------------------------- */
IF COL_LENGTH('StudioPrd_Backup.base.Project', 'AlbumDesignerId') IS NOT NULL
BEGIN
    EXEC('
        INSERT INTO StudioPrd.base.ProjectAlbum (
            ProjectTimeId, DesignerId, CreatedById, CreationTime, TenantId, Deleted)
        SELECT p.Id, p.AlbumDesignerId, p.CreatedById, p.CreationTime, p.TenantId, 0
        FROM StudioPrd_Backup.base.Project p
        WHERE p.AlbumDesignerId IS NOT NULL
          AND NOT EXISTS (
              SELECT 1 FROM StudioPrd.base.ProjectAlbum pa
              WHERE pa.ProjectTimeId = p.Id AND pa.Deleted = 0);
    ');
END
ELSE PRINT 'NOTE: StudioPrd_Backup.Project has no AlbumDesignerId column - ProjectAlbum mapping skipped.';

/* ----------------------------------------------------------------------------
   STEP 3 — ProjectExpense rows by ProjectExpenseType  (your Q3/Q4)
---------------------------------------------------------------------------- */

-- 3-a) ProjectExpenseType = 1  → ProjectEquipment
INSERT INTO StudioPrd.base.ProjectEquipment (
    ProjectTimeId, EquipmentId, Description, Cost_Amount, Cost_IsToman,
    CreatedById, CreationTime, TenantId, Deleted)
SELECT p.Id, e.ItemId, e.Title, e.Price, 1,
       e.CreatedById, e.CreationTime, p.TenantId, 0
FROM StudioPrd_Backup.base.ProjectExpense e
INNER JOIN StudioPrd_Backup.base.Project p ON p.Id = e.ProjectId
WHERE e.ProjectExpenseType = 1
  AND NOT EXISTS (
      SELECT 1 FROM StudioPrd.base.ProjectEquipment pe
      WHERE pe.ProjectTimeId = p.Id AND pe.EquipmentId = e.ItemId AND pe.Deleted = 0);

-- 3-b) ProjectExpenseType = 2  → extra ProjectTime row (LocationId = e.ItemId,
--      HallId = آتلیه item of that location/tenant; hall, if missing, is created first)

-- 3-b-i) Ensure the آتلیه Hall item exists for those expense locations
;WITH type2 AS (
    SELECT DISTINCT e.ItemId AS LocationId, p.TenantId, p.CreatedById
    FROM StudioPrd_Backup.base.ProjectExpense e
    INNER JOIN StudioPrd_Backup.base.Project p ON p.Id = e.ProjectId
    WHERE e.ProjectExpenseType = 2
)
INSERT INTO StudioPrd.base.Item (Title, CategoryId, Active, Priority, CustomerAgreement, ParentId, CreatedById, CreationTime, TenantId, Deleted)
SELECT N'آتلیه', 65, 1, 0, 0, t.LocationId, t.CreatedById, GETDATE(), t.TenantId, 0
FROM type2 t
WHERE NOT EXISTS (
    SELECT 1 FROM StudioPrd.base.Item i
    WHERE i.CategoryId = 65 AND i.Title = N'آتلیه' AND i.ParentId = t.LocationId
      AND i.TenantId = t.TenantId AND i.Deleted = 0);

-- 3-b-ii) Seed the extra ProjectTime row
;WITH expenseTimeSource AS (
    SELECT e.ProjectId, e.ItemId AS LocationId, e.CreatedById, e.CreationTime,
           p.StartDate, p.CreationTime AS ProjectCreationTime, p.TenantId
    FROM StudioPrd_Backup.base.ProjectExpense e
    INNER JOIN StudioPrd_Backup.base.Project p ON p.Id = e.ProjectId
    WHERE e.ProjectExpenseType = 2
)
INSERT INTO StudioPrd.base.ProjectTime (
    ProjectId, Date, Time, LocationId, HallId,
    StaffsActive, PhotosActive, VideosActive, AlbumActive, EquipmentsActive,
    Cost_Amount, Cost_IsToman, CreatedById, CreationTime, TenantId, Deleted)
SELECT s.ProjectId, s.StartDate, CAST(s.ProjectCreationTime AS time), s.LocationId,
    (SELECT TOP 1 i.Id FROM StudioPrd.base.Item i
     WHERE i.CategoryId = 65 AND i.Title = N'آتلیه' AND i.TenantId = s.TenantId
       AND i.ParentId = s.LocationId AND i.Deleted = 0
     ORDER BY i.Id),
    1, 1, 1, 1, 1,
    0, 1, s.CreatedById, s.CreationTime, s.TenantId, 0
FROM expenseTimeSource s
WHERE NOT EXISTS (
    SELECT 1 FROM StudioPrd.base.ProjectTime pt
    WHERE pt.ProjectId = s.ProjectId AND pt.LocationId = s.LocationId AND pt.Deleted = 0);

-- 3-d) ProjectExpenseType = 3  → ProjectStaff (StaffUserRoleId = e.ItemId)
INSERT INTO StudioPrd.base.ProjectStaff (
    ProjectTimeId, StaffUserRoleId, Cost_Amount, Cost_IsToman,
    CreatedById, CreationTime, TenantId, Deleted)
SELECT p.Id, e.ItemId, e.Price, 1,
       e.CreatedById, e.CreationTime, p.TenantId, 0
FROM StudioPrd_Backup.base.ProjectExpense e
INNER JOIN StudioPrd_Backup.base.Project p ON p.Id = e.ProjectId
WHERE e.ProjectExpenseType = 3
  AND NOT EXISTS (
      SELECT 1 FROM StudioPrd.base.ProjectStaff ps
      WHERE ps.ProjectTimeId = p.Id AND ps.StaffUserRoleId = e.ItemId AND ps.Deleted = 0);

/* ----------------------------------------------------------------------------
   STEP 4 — ProjectFile rows  (crucial mapping)
---------------------------------------------------------------------------- */

-- 4-a) ProjectFileType = 1 (photos): exactly ONE ProjectPhoto row per project;
--     Titles aggregated to JSON array in Codes, DesignerId = WorkerId (or Project.DesignerId)
;WITH photos AS (
    SELECT f.ProjectId,
           MIN(COALESCE(f.WorkerId, p.DesignerId)) AS DesignerId,
           STRING_AGG(f.Title, '","') AS TitlesCsv,
           MIN(f.Description) AS Description,
           MIN(f.CreatedById) AS CreatedById,
           MIN(f.CreationTime) AS CreationTime,
           MIN(p.TenantId) AS TenantId
    FROM StudioPrd_Backup.base.ProjectFile f
    INNER JOIN StudioPrd_Backup.base.Project p ON p.Id = f.ProjectId
    WHERE f.ProjectFileType = 1
    GROUP BY f.ProjectId
)
INSERT INTO StudioPrd.base.ProjectPhoto (
    ProjectTimeId, DesignerId, Duration, SelectCount, ThemeCount, ShotCount,
    DesignerDescription, SheetUrl, Codes, CreatedById, CreationTime, TenantId, Deleted)
SELECT ph.ProjectId, ph.DesignerId, NULL, NULL, NULL, NULL,
       ph.Description, NULL,
       '["' + ph.TitlesCsv + '"]',
       ph.CreatedById, ph.CreationTime, ph.TenantId, 0
FROM photos ph
WHERE NOT EXISTS (
    SELECT 1 FROM StudioPrd.base.ProjectPhoto pp
    WHERE pp.ProjectTimeId = ph.ProjectId AND pp.Deleted = 0);

-- 4-b) ProjectFileType = 2 (videos): ONE ProjectVideo row per file
INSERT INTO StudioPrd.base.ProjectVideo (
    ProjectTimeId, Title, VideoDuration, VideoLength, EditorId, ClipTypeId, Description,
    CreatedById, CreationTime, TenantId, Deleted)
SELECT p.Id, f.Title, 0, 0, COALESCE(f.WorkerId, p.EditorId), NULL, f.Description,
       f.CreatedById, f.CreationTime, p.TenantId, 0
FROM StudioPrd_Backup.base.ProjectFile f
INNER JOIN StudioPrd_Backup.base.Project p ON p.Id = f.ProjectId
WHERE f.ProjectFileType = 2
  AND NOT EXISTS (
      SELECT 1 FROM StudioPrd.base.ProjectVideo pv
      WHERE pv.ProjectTimeId = p.Id AND pv.Title = f.Title AND pv.CreatedById = f.CreatedById AND pv.Deleted = 0);

/* ----------------------------------------------------------------------------
   STEP 5 — ProjectProjectType rows
   (Backup Project.ProjectTypeId is a single FK; unpivot into the join table)
---------------------------------------------------------------------------- */
INSERT INTO StudioPrd.base.ProjectProjectType (ProjectId, ProjectTypeId, CreatedById, CreationTime)
SELECT p.Id, p.ProjectTypeId, p.CreatedById, p.CreationTime
FROM StudioPrd_Backup.base.Project p
WHERE p.ProjectTypeId IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM StudioPrd.base.ProjectProjectType pt
      WHERE pt.ProjectId = p.Id AND pt.ProjectTypeId = p.ProjectTypeId);

COMMIT TRANSACTION;
PRINT 'Data migration completed successfully.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @msg nvarchar(4000) = ERROR_MESSAGE();
    DECLARE @line int = ERROR_LINE();
    RAISERROR(N'Data migration failed on line %d: %s', 16, 1, @line, @msg);
END CATCH;

/* ======================================================================
   NOTES / ASSUMPTIONS
   1. ProjectTime base row uses Id = Project.Id (via IDENTITY_INSERT),
      so child ProjectTimeId references through ProjectTime.Id == Project.Id
      are stable and idempotent.
   2. Expense Type 2 creates an *additional* ProjectTime row for the same
      Project at the expense's ItemId location; the "آتلیه" hall is ensured
      for that location, and Date/Time/Cost follow the Q1 base mapping.
   3. "Cost" maps to ProjectTime.Cost_Amount = 0 (base) / e.Price (extras),
      with Cost_IsToman = 1 (تومان).
   4. ProjectVideo.VideoDuration/VideoLength are NOT NULL but have no source
      data at 20260416093606, so they are seeded as 0; adjust later if needed.
   5. CustomerFileReaction is intentionally NOT touched (your Q5 rule).
   6. Idempotent: child rows are existence-checked by natural keys, so the
      script can be re-run after a failure or to catch later additions.
   ====================================================================== */

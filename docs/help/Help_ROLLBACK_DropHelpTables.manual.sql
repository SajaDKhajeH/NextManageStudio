/* =====================================================================================================
   Help system - FULL ROLLBACK of the database part.   *** NOT RUN AUTOMATICALLY - NOT part of any migration ***
   Run by hand, on one database at a time, after taking a backup. Re-runnable (every step is guarded).
   It removes ONLY: base.HelpImage, base.HelpPageVersion, base.HelpPage, the release note added by
   ReleaseNotes_20261219_HelpDrawer and the 3 matching __EFMigrationsHistory rows. No other table is touched.
   All tutorial text, versions and uploaded tutorial images are DELETED for good - export them first
   (HelpAdmin -> "خروجی JSON") if you may want them back.
   ===================================================================================================== */
SET XACT_ABORT ON;
BEGIN TRAN;

-- 1) Help tables (children first)
IF OBJECT_ID(N'base.HelpImage', N'U')       IS NOT NULL DROP TABLE base.HelpImage;
IF OBJECT_ID(N'base.HelpPageVersion', N'U') IS NOT NULL DROP TABLE base.HelpPageVersion;
IF OBJECT_ID(N'base.HelpPage', N'U')        IS NOT NULL DROP TABLE base.HelpPage;

-- 2) The staff-visible release note the feature added (its migration's Down is empty, so EF does not remove it)
DELETE FROM base.ReleaseNoteItem
 WHERE Title = N'راهنمای جدید هر صفحه'
   AND ReleaseNoteId IN (SELECT Id FROM base.ReleaseNote WHERE ReleaseDate = '20261219');
DELETE FROM base.ReleaseNote
 WHERE ReleaseDate = '20261219'
   AND NOT EXISTS (SELECT 1 FROM base.ReleaseNoteItem i WHERE i.ReleaseNoteId = base.ReleaseNote.Id);

-- 3) Forget the migrations, so the database matches the code after the git revert
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
    DELETE FROM dbo.__EFMigrationsHistory
     WHERE MigrationId IN (N'20261219053311_Help_20261219_Tutorials',
                           N'20261219054815_Help_20261219_Audience',
                           N'20261219060401_ReleaseNotes_20261219_HelpDrawer');

COMMIT TRAN;
-- Check: SELECT name FROM sys.tables WHERE name LIKE 'Help%';   -- must return no rows
BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    CREATE TABLE [base].[HelpImage] (
        [Id] int NOT NULL IDENTITY,
        [Key] uniqueidentifier NOT NULL DEFAULT (NEWID()),
        [FileName] nvarchar(200) NOT NULL,
        [ContentType] nvarchar(50) NOT NULL,
        [Data] varbinary(max) NOT NULL,
        [CreatedAtUtc] datetime2(0) NOT NULL,
        [CreatedByName] nvarchar(200) NULL,
        CONSTRAINT [PK_HelpImage] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    CREATE TABLE [base].[HelpPage] (
        [Id] int NOT NULL IDENTITY,
        [PageKey] nvarchar(80) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(60) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_HelpPage] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    CREATE TABLE [base].[HelpPageVersion] (
        [Id] int NOT NULL IDENTITY,
        [HelpPageId] int NOT NULL,
        [VersionNo] int NOT NULL,
        [Status] tinyint NOT NULL,
        [ContentJson] nvarchar(max) NOT NULL,
        [CreatedAtUtc] datetime2(0) NOT NULL,
        [CreatedByName] nvarchar(200) NULL,
        [ModifiedAtUtc] datetime2(0) NULL,
        [ModifiedByName] nvarchar(200) NULL,
        [PublishedAtUtc] datetime2(0) NULL,
        [RestoredFromVersionNo] int NULL,
        CONSTRAINT [PK_HelpPageVersion] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HelpPageVersion_HelpPage_HelpPageId] FOREIGN KEY ([HelpPageId]) REFERENCES [base].[HelpPage] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HelpImage_Key] ON [base].[HelpImage] ([Key]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HelpPage_PageKey] ON [base].[HelpPage] ([PageKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HelpPageVersion_HelpPageId_VersionNo] ON [base].[HelpPageVersion] ([HelpPageId], [VersionNo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_HelpPageVersion_Published] ON [base].[HelpPageVersion] ([HelpPageId]) WHERE [Status] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219053311_Help_20261219_Tutorials'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219053311_Help_20261219_Tutorials', N'8.0.33');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054815_Help_20261219_Audience'
)
BEGIN
    ALTER TABLE [base].[HelpPage] ADD [Audience] tinyint NOT NULL DEFAULT CAST(0 AS tinyint);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219054815_Help_20261219_Audience'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219054815_Help_20261219_Audience', N'8.0.33');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219060401_ReleaseNotes_20261219_HelpDrawer'
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM base.ReleaseNote WHERE ReleaseDate = '20261219')
        INSERT INTO base.ReleaseNote (ReleaseDate) VALUES ('20261219');
    DECLARE @note int = (SELECT Id FROM base.ReleaseNote WHERE ReleaseDate = '20261219');
    DECLARE @order int = ISNULL((SELECT MAX(SortOrder) FROM base.ReleaseNoteItem WHERE ReleaseNoteId = @note), 0);
    IF NOT EXISTS (SELECT 1 FROM base.ReleaseNoteItem WHERE [Key] = '0ee0fdcc-26ba-436d-03f3-2f37bef465f2')
    INSERT INTO base.ReleaseNoteItem ([Key], ReleaseNoteId, Category, Area, Title, Description, Status, SortOrder)
    VALUES ('0ee0fdcc-26ba-436d-03f3-2f37bef465f2', @note, 1, N'عمومی', N'راهنمای جدید هر صفحه', N'دکمه‌ی «راهنما» در بالای صفحه (یا کلید F1) حالا آموزش همان صفحه را در یک پنل کناری نشان می‌دهد؛ با جستجو در همه‌ی آموزش‌ها و صفحه‌ی «مرکز راهنما». اگر آموزشی برای صفحه‌ای هنوز آماده نباشد، همین را به شما می‌گوید.', 1, @order + 1);

END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219060401_ReleaseNotes_20261219_HelpDrawer'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219060401_ReleaseNotes_20261219_HelpDrawer', N'8.0.33');
END;
GO

COMMIT;
GO


using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Job and education tags for the studios that never made a tag group (new studios: TenantCreatedSeedData). Deleted
    /// groups count as made, so a studio that removed its tags does not get new ones. Data only, no schema change.
    /// </summary>
    public partial class DefaultCustomerTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DECLARE @groups TABLE ([Title] nvarchar(255) NOT NULL, [Color] nvarchar(8) NOT NULL, [Priority] smallint NOT NULL);
                INSERT INTO @groups VALUES
                    (N'شغل خانم', N'#a8476a', 1),
                    (N'شغل آقا', N'#2f6690', 2),
                    (N'تحصیلات خانم', N'#8a5a9e', 3),
                    (N'تحصیلات آقا', N'#3d7a6c', 4);

                DECLARE @tags TABLE ([GroupPriority] smallint NOT NULL, [Title] nvarchar(255) NOT NULL, [Priority] smallint NOT NULL);
                INSERT INTO @tags VALUES
                    (1, N'خانه‌دار', 1), (1, N'کارمند', 2), (1, N'شغل آزاد', 3), (1, N'فرهنگی', 4), (1, N'پزشک', 5),
                    (1, N'کادر درمان', 6), (1, N'مهندس', 7), (1, N'وکیل', 8), (1, N'آرایشگر', 9), (1, N'دانشجو', 10),
                    (2, N'کارمند', 1), (2, N'شغل آزاد', 2), (2, N'فرهنگی', 3), (2, N'پزشک', 4), (2, N'کادر درمان', 5),
                    (2, N'مهندس', 6), (2, N'وکیل', 7), (2, N'نظامی', 8), (2, N'راننده', 9), (2, N'دانشجو', 10),
                    (3, N'دیپلم و کمتر', 1), (3, N'کاردانی', 2), (3, N'کارشناسی', 3), (3, N'کارشناسی ارشد', 4), (3, N'دکتری', 5),
                    (4, N'دیپلم و کمتر', 1), (4, N'کاردانی', 2), (4, N'کارشناسی', 3), (4, N'کارشناسی ارشد', 4), (4, N'دکتری', 5);

                DECLARE @created TABLE ([Id] bigint NOT NULL, [TenantId] int NOT NULL, [Priority] smallint NOT NULL);

                -- Tenant 1 is the platform's own row, not a studio. TagGroupType 2 = customer.
                INSERT INTO [base].[TagGroup] ([TenantId], [Title], [Color], [Priority], [TagGroupType], [CreatedById])
                OUTPUT inserted.[Id], inserted.[TenantId], inserted.[Priority] INTO @created
                SELECT t.[Id], g.[Title], g.[Color], g.[Priority], 2, 1
                FROM [base].[Tenant] t
                CROSS JOIN @groups g
                WHERE t.[Id] <> 1
                  AND NOT EXISTS (SELECT 1 FROM [base].[TagGroup] x WHERE x.[TenantId] = t.[Id]);

                INSERT INTO [base].[Tag] ([TenantId], [GroupId], [Title], [Priority], [CreatedById])
                SELECT c.[TenantId], c.[Id], x.[Title], x.[Priority], 1
                FROM @created c
                JOIN @tags x ON x.[GroupPriority] = c.[Priority];
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Left empty: customers may already carry these tags, and studios may have edited them.
        }
    }
}

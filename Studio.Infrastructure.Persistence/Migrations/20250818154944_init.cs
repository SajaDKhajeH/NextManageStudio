using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "base");

            migrationBuilder.CreateTable(
                name: "Category",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<short>(type: "smallint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IsSystemic = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Category", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "File",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Extention = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Path = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_File", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NotificationTemplate",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TemplateText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DescForUser = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Keywords = table.Column<string>(type: "nvarchar(511)", maxLength: 511, nullable: true),
                    Key = table.Column<string>(type: "varchar(31)", unicode: false, maxLength: 31, nullable: false),
                    SendToMother = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SendToFather = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SendDaysToEvent = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    IsBaseTemplate = table.Column<bool>(type: "bit", nullable: false),
                    SendSms = table.Column<bool>(type: "bit", nullable: false),
                    SendEmail = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationTemplate", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Page",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    ShowOnMenu = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Page", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Person",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    Gender = table.Column<byte>(type: "tinyint", nullable: false),
                    BirthDate = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    BirthDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Mobile = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true, defaultValue: ""),
                    Discriminator = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    Password = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: true),
                    MaxDiscountPriceAllow = table.Column<int>(type: "int", nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Person", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductGroup",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(1001)", maxLength: 1001, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductGroup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProjectStatus",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false, defaultValue: "#808080"),
                    StepKey = table.Column<byte>(type: "tinyint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectStatus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Role",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "varchar(59)", unicode: false, maxLength: 59, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Setting",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Key = table.Column<string>(type: "varchar(127)", unicode: false, maxLength: 127, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Setting", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tenant",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApiKey = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    Mobile = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    WebsiteUrl = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    DomainName = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    BusinessName = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenant", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Item",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<short>(type: "smallint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Priority = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    Color = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    NotificationTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PreStepNotificationTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Item", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Item_Category_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "base",
                        principalTable: "Category",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Item_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Item_NotificationTemplate_NotificationTemplateId",
                        column: x => x.NotificationTemplateId,
                        principalSchema: "base",
                        principalTable: "NotificationTemplate",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Item_NotificationTemplate_PreStepNotificationTemplateId",
                        column: x => x.PreStepNotificationTemplateId,
                        principalSchema: "base",
                        principalTable: "NotificationTemplate",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Family",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FatherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MotherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DiscoveryMethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    MarriageDate = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    MarriageDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Address = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Tel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true, defaultValue: ""),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Family", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Family_Person_FatherId",
                        column: x => x.FatherId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Family_Person_MotherId",
                        column: x => x.MotherId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Notification",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NotificationTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Mobile = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    SendAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    SentTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SuccessId = table.Column<string>(type: "nvarchar(127)", maxLength: 127, nullable: true),
                    Cost = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    FailedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    FailedText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsSms = table.Column<bool>(type: "bit", nullable: false),
                    IsEmail = table.Column<bool>(type: "bit", nullable: false),
                    Canceled = table.Column<bool>(type: "bit", nullable: false),
                    CanceledById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CanceledTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notification", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notification_NotificationTemplate_NotificationTemplateId",
                        column: x => x.NotificationTemplateId,
                        principalSchema: "base",
                        principalTable: "NotificationTemplate",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notification_Person_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationTemplateUser",
                schema: "base",
                columns: table => new
                {
                    NotificationTemplatesId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsersId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationTemplateUser", x => new { x.NotificationTemplatesId, x.UsersId });
                    table.ForeignKey(
                        name: "FK_NotificationTemplateUser_NotificationTemplate_NotificationTemplatesId",
                        column: x => x.NotificationTemplatesId,
                        principalSchema: "base",
                        principalTable: "NotificationTemplate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_NotificationTemplateUser_Person_UsersId",
                        column: x => x.UsersId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "Product",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    SalePrice = table.Column<decimal>(type: "decimal(18,0)", nullable: true),
                    BuyPriceInitialInventory = table.Column<decimal>(type: "decimal(18,0)", nullable: true),
                    InitialInventoryCount = table.Column<int>(type: "int", nullable: true),
                    GroupId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    CheckInventory = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Product_ProductGroup_GroupId",
                        column: x => x.GroupId,
                        principalSchema: "base",
                        principalTable: "ProductGroup",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "UserRole",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRole", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserRole_Person_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRole_Role_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "base",
                        principalTable: "Role",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Cost",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpenseTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Date = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    PayTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackingCode = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    PayFromId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayToId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cost", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cost_Item_ExpenseTypeId",
                        column: x => x.ExpenseTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Cost_Item_PayTypeId",
                        column: x => x.PayTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Cost_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Cost_Person_PayFromId",
                        column: x => x.PayFromId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Cost_Person_PayToId",
                        column: x => x.PayToId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Child",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    Gender = table.Column<byte>(type: "tinyint", nullable: false),
                    BirthDate = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    BirthDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    HospitalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId1 = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Child", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Child_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Child_Family_FamilyId1",
                        column: x => x.FamilyId1,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Child_Item_HospitalId",
                        column: x => x.HospitalId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Project",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ProjectTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    StartDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    EndDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    EndDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesginerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DesignerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EditorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StatusId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PicturesDirectory = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DesignerStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EditorStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsForce = table.Column<bool>(type: "bit", nullable: false),
                    VideosDirectory = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsFailed = table.Column<bool>(type: "bit", nullable: false),
                    FailedReasonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FailedDesc = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Project", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Project_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Project_Item_DesignerStepId",
                        column: x => x.DesignerStepId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Project_Item_EditorStepId",
                        column: x => x.EditorStepId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Project_Item_FailedReasonId",
                        column: x => x.FailedReasonId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Project_Item_ProjectTypeId",
                        column: x => x.ProjectTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Project_Person_DesignerId",
                        column: x => x.DesignerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Project_Person_EditorId",
                        column: x => x.EditorId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Project_ProjectStatus_StatusId",
                        column: x => x.StatusId,
                        principalSchema: "base",
                        principalTable: "ProjectStatus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "DataPermission",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    UserRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanView = table.Column<bool>(type: "bit", nullable: false),
                    CanGoNext = table.Column<bool>(type: "bit", nullable: false),
                    CanGoPre = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataPermission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DataPermission_UserRole_UserRoleId",
                        column: x => x.UserRoleId,
                        principalSchema: "base",
                        principalTable: "UserRole",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "Permission",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PageId = table.Column<short>(type: "smallint", nullable: false),
                    UserRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreationBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Permission_Page_PageId",
                        column: x => x.PageId,
                        principalSchema: "base",
                        principalTable: "Page",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Permission_UserRole_UserRoleId",
                        column: x => x.UserRoleId,
                        principalSchema: "base",
                        principalTable: "UserRole",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "Invoice",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    DateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SumPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SumDiscount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TaxPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TaxPercent = table.Column<byte>(type: "tinyint", nullable: false),
                    PaidPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DetailCount = table.Column<byte>(type: "tinyint", nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsArchive = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoice", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invoice_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Invoice_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProjectCheckListItem",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckListCategory = table.Column<byte>(type: "tinyint", nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoneTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    DoneById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDone = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectId1 = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectId2 = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectCheckListItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectCheckListItem_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_ProjectCheckListItem_Person_DoneById",
                        column: x => x.DoneById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectCheckListItem_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectCheckListItem_Project_ProjectId1",
                        column: x => x.ProjectId1,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectCheckListItem_Project_ProjectId2",
                        column: x => x.ProjectId2,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProjectExpense",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectId1 = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectId2 = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectExpense", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectExpense_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectExpense_Project_ProjectId1",
                        column: x => x.ProjectId1,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectExpense_Project_ProjectId2",
                        column: x => x.ProjectId2,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProjectFile",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectId1 = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectFile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectFile_File_FileId",
                        column: x => x.FileId,
                        principalSchema: "base",
                        principalTable: "File",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectFile_Person_WorkerId",
                        column: x => x.WorkerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectFile_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectFile_Project_ProjectId1",
                        column: x => x.ProjectId1,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProjectLog",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignerStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EditorStepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectStatusId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectLog_Item_DesignerStepId",
                        column: x => x.DesignerStepId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectLog_Item_EditorStepId",
                        column: x => x.EditorStepId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectLog_ProjectStatus_ProjectStatusId",
                        column: x => x.ProjectStatusId,
                        principalSchema: "base",
                        principalTable: "ProjectStatus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_ProjectLog_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceChange",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangeText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceChange_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceDetail",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    SumPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    BuyPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceDetail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceDetail_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvoiceDetail_Product_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "base",
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pay",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BedPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    BesPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Date = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    MiladiDate = table.Column<DateTime>(type: "date", nullable: false),
                    PayTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CashBankId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TrackingCode = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pay_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Pay_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Pay_Item_CashBankId",
                        column: x => x.CashBankId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Pay_Item_PayTypeId",
                        column: x => x.PayTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Pay_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Pay_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Schedule",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Date = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MiladiDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Time = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    SchedulerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PhotoTopicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Duration = table.Column<int>(type: "int", nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsCanceled = table.Column<bool>(type: "bit", nullable: false),
                    CancelCauseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancelDesc = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Schedule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Schedule_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Schedule_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Schedule_Item_CancelCauseId",
                        column: x => x.CancelCauseId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Schedule_Item_LocationId",
                        column: x => x.LocationId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Schedule_Item_PhotoTopicId",
                        column: x => x.PhotoTopicId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_Schedule_Person_SchedulerId",
                        column: x => x.SchedulerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Schedule_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "IsSystemic", "Title" },
                values: new object[,]
                {
                    { (short)0, false, "بدون دسته بندی" },
                    { (short)10, false, "نحوه آشنایی" },
                    { (short)20, true, "نحوه پرداخت" },
                    { (short)40, false, " بیمارستان محل تولد" },
                    { (short)50, false, "نوع هزینه" },
                    { (short)60, false, "لوکیشن" },
                    { (short)70, false, "صندوق و بانک" },
                    { (short)80, false, "نوع پروژه" },
                    { (short)90, false, "تجهیزات پروژه" },
                    { (short)100, false, "علت لغو نوبت" },
                    { (short)110, false, "علت عدم موفقیت پروژه" },
                    { (short)120, false, "مراحل آماده سازی عکس" },
                    { (short)130, false, "مراحل آماده سازی فیلم" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[,]
                {
                    { (short)1, "Dashboard.aspx", 1, true, "داشبورد" },
                    { (short)2, "Personnel.aspx", 10, true, "مدیریت پرسنل" },
                    { (short)3, "Family.aspx", 20, true, "مدیریت خانواده ها" },
                    { (short)4, "ManageInvoice.aspx", 30, true, "مدیریت فاکتورها" },
                    { (short)6, "FactorPaids.aspx", 50, true, "مدیریت پرداختی ها" },
                    { (short)7, "Products.aspx", 60, true, "مدیریت کالاها" },
                    { (short)8, "Cost.aspx", 70, true, "هزینه ها" },
                    { (short)9, "SendSms.aspx", 80, true, "ارسال پیامک" },
                    { (short)10, "QueueSMS.aspx", 90, true, "صف پیامک" },
                    { (short)11, "BasicData.aspx", 100, true, "اطلاعات پایه" },
                    { (short)12, "Reports.aspx", 110, true, "گزارش ها" },
                    { (short)14, "OnlineAppointmentSettings.aspx", 130, true, "تنظیمات نوبت دهی آنلاین" },
                    { (short)15, "ManageProject.aspx", 21, true, "مدیریت پروژه" },
                    { (short)16, "DesignerProcessPhoto.aspx", 25, true, "آماده سازی عکس" },
                    { (short)17, "EditorProcessVideo.aspx", 28, true, "آماده سازی فیلم" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Person",
                columns: new[] { "Id", "Active", "Address", "BirthDate", "BirthDateMiladi", "CreatedById", "CreationTime", "Deleted", "DeletedById", "DeletedTime", "Description", "Discriminator", "FirstName", "Gender", "LastName", "MaxDiscountPriceAllow", "Mobile", "ModifiedById", "ModifiedTime", "Password", "Phone", "TenantId", "UserName" },
                values: new object[] { new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), false, "", null, null, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified), true, null, null, "", "User", "مدیر", (byte)2, "اصلی", null, "", null, null, "admin", "", 1, "admin" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Role",
                columns: new[] { "Id", "Name", "Title" },
                values: new object[,]
                {
                    { (byte)1, "Admin", "مدیر" },
                    { (byte)2, "DesignSupervisor", "سرپرست طراحی" },
                    { (byte)3, "Designer", "طراح" },
                    { (byte)4, "Photographer", "عکاس" },
                    { (byte)5, "Secretary", "منشی" },
                    { (byte)7, "Editor", "تدوینگر" },
                    { (byte)8, "Videographer", "فیلمبردار" },
                    { (byte)9, "EditorSupervisor", "سرپرست تدوین" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Tenant",
                columns: new[] { "Id", "Active", "ApiKey", "BusinessName", "CreationTime", "DomainName", "FullName", "Mobile", "WebsiteUrl" },
                values: new object[] { 1, false, "SajadAPIkEYYYYy", "مدیر کل سیستم", new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified), "-", "سجاد خواجه", "09132391801", "-" });

            migrationBuilder.CreateIndex(
                name: "IX_Child_FamilyId",
                schema: "base",
                table: "Child",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Child_FamilyId1",
                schema: "base",
                table: "Child",
                column: "FamilyId1");

            migrationBuilder.CreateIndex(
                name: "IX_Child_HospitalId",
                schema: "base",
                table: "Child",
                column: "HospitalId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_CreatedById",
                schema: "base",
                table: "Cost",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_ExpenseTypeId",
                schema: "base",
                table: "Cost",
                column: "ExpenseTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_PayFromId",
                schema: "base",
                table: "Cost",
                column: "PayFromId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_PayToId",
                schema: "base",
                table: "Cost",
                column: "PayToId");

            migrationBuilder.CreateIndex(
                name: "IX_Cost_PayTypeId",
                schema: "base",
                table: "Cost",
                column: "PayTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_DataPermission_UserRoleId",
                schema: "base",
                table: "DataPermission",
                column: "UserRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Family_FatherId",
                schema: "base",
                table: "Family",
                column: "FatherId");

            migrationBuilder.CreateIndex(
                name: "IX_Family_MotherId",
                schema: "base",
                table: "Family",
                column: "MotherId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_FamilyId",
                schema: "base",
                table: "Invoice",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_ProjectId",
                schema: "base",
                table: "Invoice",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChange_InvoiceId",
                schema: "base",
                table: "InvoiceChange",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceDetail_InvoiceId",
                schema: "base",
                table: "InvoiceDetail",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceDetail_ProductId",
                schema: "base",
                table: "InvoiceDetail",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Item_CategoryId",
                schema: "base",
                table: "Item",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Item_ItemId",
                schema: "base",
                table: "Item",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Item_NotificationTemplateId",
                schema: "base",
                table: "Item",
                column: "NotificationTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_Item_PreStepNotificationTemplateId",
                schema: "base",
                table: "Item",
                column: "PreStepNotificationTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_NotificationTemplateId",
                schema: "base",
                table: "Notification",
                column: "NotificationTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_PersonId",
                schema: "base",
                table: "Notification",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationTemplateUser_UsersId",
                schema: "base",
                table: "NotificationTemplateUser",
                column: "UsersId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_CashBankId",
                schema: "base",
                table: "Pay",
                column: "CashBankId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_CreatedById",
                schema: "base",
                table: "Pay",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_FamilyId",
                schema: "base",
                table: "Pay",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_InvoiceId",
                schema: "base",
                table: "Pay",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_PayTypeId",
                schema: "base",
                table: "Pay",
                column: "PayTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_ProjectId",
                schema: "base",
                table: "Pay",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Permission_PageId",
                schema: "base",
                table: "Permission",
                column: "PageId");

            migrationBuilder.CreateIndex(
                name: "IX_Permission_UserRoleId",
                schema: "base",
                table: "Permission",
                column: "UserRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Product_GroupId",
                schema: "base",
                table: "Product",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_DesignerId",
                schema: "base",
                table: "Project",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_DesignerStepId",
                schema: "base",
                table: "Project",
                column: "DesignerStepId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_EditorId",
                schema: "base",
                table: "Project",
                column: "EditorId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_EditorStepId",
                schema: "base",
                table: "Project",
                column: "EditorStepId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_FailedReasonId",
                schema: "base",
                table: "Project",
                column: "FailedReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_FamilyId",
                schema: "base",
                table: "Project",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_ProjectTypeId",
                schema: "base",
                table: "Project",
                column: "ProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_StatusId",
                schema: "base",
                table: "Project",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_DoneById",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "DoneById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ItemId",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId2",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId2");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_ProjectId",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_ProjectId1",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_ProjectId2",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId2");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_FileId",
                schema: "base",
                table: "ProjectFile",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_ProjectId",
                schema: "base",
                table: "ProjectFile",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_ProjectId1",
                schema: "base",
                table: "ProjectFile",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_WorkerId",
                schema: "base",
                table: "ProjectFile",
                column: "WorkerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_DesignerStepId",
                schema: "base",
                table: "ProjectLog",
                column: "DesignerStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_EditorStepId",
                schema: "base",
                table: "ProjectLog",
                column: "EditorStepId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectStatusId",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_CancelCauseId",
                schema: "base",
                table: "Schedule",
                column: "CancelCauseId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_FamilyId",
                schema: "base",
                table: "Schedule",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_InvoiceId",
                schema: "base",
                table: "Schedule",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_LocationId",
                schema: "base",
                table: "Schedule",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_PhotoTopicId",
                schema: "base",
                table: "Schedule",
                column: "PhotoTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_ProjectId",
                schema: "base",
                table: "Schedule",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_SchedulerId",
                schema: "base",
                table: "Schedule",
                column: "SchedulerId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_RoleId",
                schema: "base",
                table: "UserRole",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_UserId",
                schema: "base",
                table: "UserRole",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Child",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Cost",
                schema: "base");

            migrationBuilder.DropTable(
                name: "DataPermission",
                schema: "base");

            migrationBuilder.DropTable(
                name: "InvoiceChange",
                schema: "base");

            migrationBuilder.DropTable(
                name: "InvoiceDetail",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Notification",
                schema: "base");

            migrationBuilder.DropTable(
                name: "NotificationTemplateUser",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Pay",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Permission",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectCheckListItem",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectExpense",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectFile",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectLog",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Schedule",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Setting",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Tenant",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Product",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Page",
                schema: "base");

            migrationBuilder.DropTable(
                name: "UserRole",
                schema: "base");

            migrationBuilder.DropTable(
                name: "File",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Invoice",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProductGroup",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Role",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Project",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Family",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Item",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectStatus",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Person",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Category",
                schema: "base");

            migrationBuilder.DropTable(
                name: "NotificationTemplate",
                schema: "base");
        }
    }
}

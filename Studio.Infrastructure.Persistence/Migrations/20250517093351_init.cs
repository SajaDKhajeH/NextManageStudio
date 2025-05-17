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
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Category", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Family",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FatherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MotherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DiscoveryMethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    MarriageDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: true),
                    MarriageDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Address = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Tel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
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
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceChange", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceStatus",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(110)", maxLength: 110, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    NotificationTemplate = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsRemovable = table.Column<bool>(type: "bit", nullable: false),
                    IsEditable = table.Column<bool>(type: "bit", nullable: false),
                    SendToFather = table.Column<bool>(type: "bit", nullable: false),
                    SendToMother = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_InvoiceStatus", x => x.Id);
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
                    BirthDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: true),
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
                name: "Item",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<short>(type: "smallint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Priority = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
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
                        onDelete: ReferentialAction.Cascade);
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
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Permission_Person_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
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
                    Priority = table.Column<int>(type: "int", nullable: true),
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
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoleUser",
                schema: "base",
                columns: table => new
                {
                    RolesId = table.Column<byte>(type: "tinyint", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleUser", x => new { x.RolesId, x.UserId });
                    table.ForeignKey(
                        name: "FK_RoleUser_Person_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RoleUser_Role_RolesId",
                        column: x => x.RolesId,
                        principalSchema: "base",
                        principalTable: "Role",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Child",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: false),
                    Gender = table.Column<byte>(type: "tinyint", nullable: false),
                    BirthDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    BirthDateMiladi = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    HospitalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                        name: "FK_Child_Item_HospitalId",
                        column: x => x.HospitalId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Invoice",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceStatusId = table.Column<int>(type: "int", nullable: false),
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
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsForceDesign = table.Column<bool>(type: "bit", nullable: false),
                    TypePhotographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PhotographerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DesignerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsGift = table.Column<bool>(type: "bit", nullable: false),
                    IsArchive = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Delivered = table.Column<bool>(type: "bit", nullable: false),
                    LastChangeId = table.Column<long>(type: "bigint", nullable: true),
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
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Invoice_InvoiceChange_LastChangeId",
                        column: x => x.LastChangeId,
                        principalSchema: "base",
                        principalTable: "InvoiceChange",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Invoice_InvoiceStatus_InvoiceStatusId",
                        column: x => x.InvoiceStatusId,
                        principalSchema: "base",
                        principalTable: "InvoiceStatus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Invoice_Item_TypePhotographyId",
                        column: x => x.TypePhotographyId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Invoice_Person_DesignerId",
                        column: x => x.DesignerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Invoice_Person_PhotographerId",
                        column: x => x.PhotographerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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
                    ShotCount = table.Column<short>(type: "smallint", nullable: false),
                    IsGift = table.Column<bool>(type: "bit", nullable: false),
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

            migrationBuilder.InsertData(
                schema: "base",
                table: "Category",
                columns: new[] { "Id", "Title" },
                values: new object[,]
                {
                    { (short)6, "نحوه آشنایی" },
                    { (short)10, "موضوع عکاسی" },
                    { (short)12, " بیمارستان محل تولد" },
                    { (short)13, "نوع هزینه" },
                    { (short)15, "لوکیشن" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "InvoiceStatus",
                columns: new[] { "Id", "Active", "CreatedById", "CreationTime", "DeletedById", "DeletedTime", "IsEditable", "IsRemovable", "ModifiedById", "ModifiedTime", "NotificationTemplate", "Priority", "SendToFather", "SendToMother", "TenantId", "Title" },
                values: new object[,]
                {
                    { 1, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "", 1, false, false, 1, "پیش فاکتور" },
                    { 2, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "سلام {{عنوان خانواده}} عزیز سفارش شما منتظر تایید شما برای ارسال به چاپخانه هست", 2, false, false, 1, "در انتظار تایید مشتری" },
                    { 3, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "", 3, false, false, 1, "در انتظار انتخاب توسط مشتری" },
                    { 4, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "", 4, false, false, 1, "آماده برای طراحی" },
                    { 5, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "سلام {{عنوان خانواده}} عزیز سفارش شما در دست طراحی قرار گرفته است", 5, false, false, 1, "در دست طراحی" },
                    { 6, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "سلام {{عنوان خانواده}} عزیز سفارش شما آماده چاپ هست", 6, false, false, 1, "آماده برای چاپ" },
                    { 7, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "سلام {{عنوان خانواده}} عزیز سفارش شما به چاپخانه ارسال شد", 7, false, false, 1, "ارسال به چاپخانه" },
                    { 8, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "سلام {{عنوان خانواده}} عزیز سفارش شما آماده تحویل هست", 8, false, false, 1, "آماده تحویل" },
                    { 9, true, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, true, false, null, null, "", 9, false, false, 1, "تحویل به مشتری" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[,]
                {
                    { (short)1, "Dashboard.aspx", 1, true, "داشبورد" },
                    { (short)2, "Personnel.aspx", 2, true, "مدیریت پرسنل" },
                    { (short)3, "Family.aspx", 3, true, "مدیریت خانواده ها" },
                    { (short)4, "ManageInvoice.aspx", 4, true, "مدیریت فاکتورها" },
                    { (short)5, "RequestStatus.aspx", 5, true, "وضعیت فاکتورها" },
                    { (short)6, "FactorPaids.aspx", 6, true, "مدیریت پرداختی ها" },
                    { (short)7, "Products.aspx", 7, true, "مدیریت کالاها" },
                    { (short)8, "Cost.aspx", 8, true, "هزینه ها" },
                    { (short)9, "SendSms.aspx", 9, true, "ارسال پیامک" },
                    { (short)10, "QueueSMS.aspx", 10, true, "صف پیامک" },
                    { (short)11, "BasicData.aspx", 11, true, "اطلاعات پایه" },
                    { (short)12, "Reports.aspx", 12, true, "گزارش ها" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "Title" },
                values: new object[] { (short)13, "AddEditFactor.aspx", 5, "ثبت فاکتور" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[,]
                {
                    { (short)14, "OnlineAppointmentSettings.aspx", 11, true, "تنظیمات نوبت دهی آنلاین" },
                    { (short)15, "Permission.aspx", 13, true, "دسترسی ها" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Person",
                columns: new[] { "Id", "Active", "Address", "BirthDate", "BirthDateMiladi", "CreatedById", "CreationTime", "DeletedById", "DeletedTime", "Description", "Discriminator", "FirstName", "Gender", "LastName", "MaxDiscountPriceAllow", "Mobile", "ModifiedById", "ModifiedTime", "Password", "Phone", "TenantId", "UserName" },
                values: new object[,]
                {
                    { new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"), true, "", null, null, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified), null, null, "", "User", "مدیر", (byte)2, "سیستم", null, "", null, null, "1", "", 1, "admin" },
                    { new Guid("98377e94-9a06-4592-8b76-45b4536839c8"), true, "", null, null, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2025, 5, 9, 14, 26, 15, 17, DateTimeKind.Unspecified), null, null, "", "User", "منشی", (byte)1, "سیس دار", null, "", null, null, "1", "", 1, "m" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "ProductGroup",
                columns: new[] { "Id", "Active", "CreatedById", "CreationTime", "DeletedById", "DeletedTime", "Description", "ModifiedById", "ModifiedTime", "TenantId", "Title" },
                values: new object[,]
                {
                    { 4, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 1, 913, DateTimeKind.Unspecified), null, null, null, null, null, 0, "شاسی" },
                    { 5, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 7, 803, DateTimeKind.Unspecified), null, null, null, null, null, 0, "قاب" },
                    { 6, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 2, 22, 16, 15, 430, DateTimeKind.Unspecified), null, null, null, null, null, 0, "چاپ" },
                    { 7, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 17, 10, 12, 18, 200, DateTimeKind.Unspecified), null, null, null, null, null, 0, "آلبوم" },
                    { 8, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 17, 10, 12, 24, 717, DateTimeKind.Unspecified), null, null, null, null, null, 0, "ترکیبی" },
                    { 9, true, new Guid("00000000-0000-0000-0000-000000000000"), new DateTime(2024, 12, 22, 12, 10, 47, 947, DateTimeKind.Unspecified), null, null, null, null, null, 0, "فایل ادیت شده" }
                });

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
                    { (byte)5, "Secretary", "منشی" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Setting",
                columns: new[] { "Id", "Key", "TenantId", "Value" },
                values: new object[,]
                {
                    { (short)1, "IsToman", 1, "1" },
                    { (short)2, "StudioName", 1, "Mahya" },
                    { (short)3, "KavenegarApiKey", 1, "KavenegarApiKey" },
                    { (short)4, "KavenegarSender", 1, "KavenegarSender" }
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "RoleUser",
                columns: new[] { "RolesId", "UserId" },
                values: new object[,]
                {
                    { (byte)1, new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf") },
                    { (byte)5, new Guid("98377e94-9a06-4592-8b76-45b4536839c8") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Child_FamilyId",
                schema: "base",
                table: "Child",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Child_HospitalId",
                schema: "base",
                table: "Child",
                column: "HospitalId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_DesignerId",
                schema: "base",
                table: "Invoice",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_FamilyId",
                schema: "base",
                table: "Invoice",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_InvoiceStatusId",
                schema: "base",
                table: "Invoice",
                column: "InvoiceStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_LastChangeId",
                schema: "base",
                table: "Invoice",
                column: "LastChangeId",
                unique: true,
                filter: "[LastChangeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_PhotographerId",
                schema: "base",
                table: "Invoice",
                column: "PhotographerId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_TypePhotographyId",
                schema: "base",
                table: "Invoice",
                column: "TypePhotographyId");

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
                name: "IX_Permission_PageId",
                schema: "base",
                table: "Permission",
                column: "PageId");

            migrationBuilder.CreateIndex(
                name: "IX_Permission_UserId",
                schema: "base",
                table: "Permission",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Product_GroupId",
                schema: "base",
                table: "Product",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_RoleUser_UserId",
                schema: "base",
                table: "RoleUser",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Child",
                schema: "base");

            migrationBuilder.DropTable(
                name: "InvoiceDetail",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Permission",
                schema: "base");

            migrationBuilder.DropTable(
                name: "RoleUser",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Setting",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Invoice",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Product",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Page",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Role",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Family",
                schema: "base");

            migrationBuilder.DropTable(
                name: "InvoiceChange",
                schema: "base");

            migrationBuilder.DropTable(
                name: "InvoiceStatus",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Item",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Person",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProductGroup",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Category",
                schema: "base");
        }
    }
}

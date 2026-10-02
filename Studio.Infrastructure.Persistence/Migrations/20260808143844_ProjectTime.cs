using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustomerFileReaction_ProjectFile_ProjectFileId",
                schema: "base",
                table: "CustomerFileReaction");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_AlbumSizeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_AlbumTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_ProjectTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Person_AlbumDesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Person_DesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Person_EditorId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropTable(
                name: "ProjectExpense",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectFile",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumDesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumSizeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_AlbumTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_DesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_EditorId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_ProjectTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumDesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumExtraPageCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumPageCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumSizeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "AlbumTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "DesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "EditorId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "EndDate",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "EndDateMiladi",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotoSelectCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotoShotCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotoThemeCount",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PhotographyDuration",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "PicturesDirectory",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "ProjectTypeId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "StartDate",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "StartDateMiladi",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "SubmitStatus",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "VideosDirectory",
                schema: "base",
                table: "Project");

            migrationBuilder.RenameColumn(
                name: "ProjectFileId",
                schema: "base",
                table: "CustomerFileReaction",
                newName: "ProjectPhotoId");

            migrationBuilder.RenameIndex(
                name: "IX_CustomerFileReaction_ProjectFileId",
                schema: "base",
                table: "CustomerFileReaction",
                newName: "IX_CustomerFileReaction_ProjectPhotoId");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "base",
                table: "Project",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.CreateTable(
                name: "ProjectProjectType",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectTypeId = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectProjectType", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectProjectType_Item_ProjectTypeId",
                        column: x => x.ProjectTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectProjectType_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectProjectType_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTime",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    Date = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    Time = table.Column<TimeSpan>(type: "time(0)", nullable: true),
                    LocationId = table.Column<long>(type: "bigint", nullable: false),
                    HallId = table.Column<long>(type: "bigint", nullable: false),
                    StaffsActive = table.Column<bool>(type: "bit", nullable: false),
                    PhotosActive = table.Column<bool>(type: "bit", nullable: false),
                    VideosActive = table.Column<bool>(type: "bit", nullable: false),
                    AlbumActive = table.Column<bool>(type: "bit", nullable: false),
                    EquipmentsActive = table.Column<bool>(type: "bit", nullable: false),
                    Cost_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cost_IsToman = table.Column<bool>(type: "bit", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectTime", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectTime_Item_HallId",
                        column: x => x.HallId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectTime_Item_LocationId",
                        column: x => x.LocationId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectTime_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectTime_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectAlbum",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    DesignerId = table.Column<long>(type: "bigint", nullable: true),
                    SizeId = table.Column<long>(type: "bigint", nullable: true),
                    TypeId = table.Column<long>(type: "bigint", nullable: true),
                    PageCount = table.Column<int>(type: "int", nullable: true),
                    ExtraPageCount = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectAlbum", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectAlbum_Item_SizeId",
                        column: x => x.SizeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectAlbum_Item_TypeId",
                        column: x => x.TypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectAlbum_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectAlbum_Person_DesignerId",
                        column: x => x.DesignerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProjectAlbum_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectEquipment",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    EquipmentId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Cost_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cost_IsToman = table.Column<bool>(type: "bit", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectEquipment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectEquipment_Item_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectEquipment_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectEquipment_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectPhoto",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    DesignerId = table.Column<long>(type: "bigint", nullable: true),
                    Duration = table.Column<int>(type: "int", nullable: true),
                    SelectCount = table.Column<int>(type: "int", nullable: true),
                    ThemeCount = table.Column<int>(type: "int", nullable: true),
                    ShotCount = table.Column<int>(type: "int", nullable: true),
                    DesignerDescription = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    SheetUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Codes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectPhoto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectPhoto_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectPhoto_Person_DesignerId",
                        column: x => x.DesignerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProjectPhoto_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectStaff",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    StaffUserRoleId = table.Column<long>(type: "bigint", nullable: false),
                    Cost_Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cost_IsToman = table.Column<bool>(type: "bit", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectStaff", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectStaff_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectStaff_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectStaff_UserRole_StaffUserRoleId",
                        column: x => x.StaffUserRoleId,
                        principalSchema: "base",
                        principalTable: "UserRole",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectVideo",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    VideoDuration = table.Column<int>(type: "int", nullable: false),
                    VideoLength = table.Column<int>(type: "int", nullable: false),
                    EditorId = table.Column<long>(type: "bigint", nullable: true),
                    ClipTypeId = table.Column<long>(type: "bigint", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectVideo_Item_ClipTypeId",
                        column: x => x.ClipTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProjectVideo_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectVideo_Person_EditorId",
                        column: x => x.EditorId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProjectVideo_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAlbum_CreatedById",
                schema: "base",
                table: "ProjectAlbum",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAlbum_DesignerId",
                schema: "base",
                table: "ProjectAlbum",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAlbum_ProjectTimeId",
                schema: "base",
                table: "ProjectAlbum",
                column: "ProjectTimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAlbum_SizeId",
                schema: "base",
                table: "ProjectAlbum",
                column: "SizeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectAlbum_TypeId",
                schema: "base",
                table: "ProjectAlbum",
                column: "TypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectEquipment_CreatedById",
                schema: "base",
                table: "ProjectEquipment",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectEquipment_EquipmentId",
                schema: "base",
                table: "ProjectEquipment",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectEquipment_ProjectTimeId",
                schema: "base",
                table: "ProjectEquipment",
                column: "ProjectTimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectPhoto_CreatedById",
                schema: "base",
                table: "ProjectPhoto",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectPhoto_DesignerId",
                schema: "base",
                table: "ProjectPhoto",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectPhoto_ProjectTimeId",
                schema: "base",
                table: "ProjectPhoto",
                column: "ProjectTimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectProjectType_CreatedById",
                schema: "base",
                table: "ProjectProjectType",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectProjectType_ProjectId_ProjectTypeId",
                schema: "base",
                table: "ProjectProjectType",
                columns: new[] { "ProjectId", "ProjectTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectProjectType_ProjectTypeId",
                schema: "base",
                table: "ProjectProjectType",
                column: "ProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStaff_CreatedById",
                schema: "base",
                table: "ProjectStaff",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStaff_ProjectTimeId",
                schema: "base",
                table: "ProjectStaff",
                column: "ProjectTimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStaff_StaffUserRoleId",
                schema: "base",
                table: "ProjectStaff",
                column: "StaffUserRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTime_CreatedById",
                schema: "base",
                table: "ProjectTime",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTime_Date_Time_LocationId_HallId_ProjectId_TenantId",
                schema: "base",
                table: "ProjectTime",
                columns: new[] { "Date", "Time", "LocationId", "HallId", "ProjectId", "TenantId" },
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTime_HallId",
                schema: "base",
                table: "ProjectTime",
                column: "HallId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTime_LocationId",
                schema: "base",
                table: "ProjectTime",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTime_ProjectId",
                schema: "base",
                table: "ProjectTime",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectVideo_ClipTypeId",
                schema: "base",
                table: "ProjectVideo",
                column: "ClipTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectVideo_CreatedById",
                schema: "base",
                table: "ProjectVideo",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectVideo_EditorId",
                schema: "base",
                table: "ProjectVideo",
                column: "EditorId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectVideo_ProjectTimeId",
                schema: "base",
                table: "ProjectVideo",
                column: "ProjectTimeId");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerFileReaction_ProjectPhoto_ProjectPhotoId",
                schema: "base",
                table: "CustomerFileReaction",
                column: "ProjectPhotoId",
                principalSchema: "base",
                principalTable: "ProjectPhoto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. ایجاد ProjectTime پیش‌فرض برای هر Project
            migrationBuilder.Sql(@"

INSERT INTO [base].[Item] (CategoryId, Title, Active, Priority, CreationTime, CreatedById, TenantId, Deleted, ParentId)
SELECT 60, N'آتلیه', 1, 3000, GETDATE(), 1, t.Id, 0, NULL
FROM [base].[Tenant] t
WHERE NOT EXISTS (
    SELECT 1 FROM [base].[Item] 
    WHERE TenantId = t.Id AND CategoryId = 60 AND Title = N'آتلیه' AND Deleted = 0
);


INSERT INTO [base].[Item] (CategoryId, Title, Active, Priority, CreationTime, CreatedById, TenantId, Deleted, ParentId)
SELECT 65, N'آتلیه', 1, 3000, GETDATE(), 1, t.Id, 0, loc.Id
FROM [base].[Tenant] t
INNER JOIN [base].[Item] loc ON loc.TenantId = t.Id AND loc.CategoryId = 60 AND loc.Title = N'آتلیه' AND loc.Deleted = 0
WHERE NOT EXISTS (
    SELECT 1 FROM [base].[Item] 
    WHERE TenantId = t.Id AND CategoryId = 65 AND Title = N'آتلیه' AND Deleted = 0
);

-- 3. ProjectTime با locationId و hallId واقعی
INSERT INTO [base].[ProjectTime] 
    (ProjectId, Date, [Time], LocationId, HallId,
     Cost_Amount, Cost_IsToman,
     StaffsActive, PhotosActive, VideosActive, AlbumActive, EquipmentsActive,
     TenantId, Deleted)
SELECT 
    p.Id,
    ISNULL(CONVERT(varchar(10), p.StartDateMiladi, 120), '1400/01/01'),
    CONVERT(time(0), ISNULL(p.StartDateMiladi, '00:00:00')),
    loc.Id,
    hall.Id,
    0, 1, 1, 1, 1, 1, 1,
    p.TenantId, 0
FROM [base].[Project] p
INNER JOIN [base].[Item] loc  ON loc.TenantId = p.TenantId AND loc.CategoryId = 60 AND loc.Title = N'آتلیه' AND loc.Deleted = 0
INNER JOIN [base].[Item] hall ON hall.TenantId = p.TenantId AND hall.CategoryId = 65 AND hall.Title = N'آتلیه' AND hall.Deleted = 0 AND hall.ParentId = loc.Id;

");

            // 2. ProjectEquipment از ProjectExpense (type=1)
            migrationBuilder.Sql(@"
    INSERT INTO [base].[ProjectEquipment]
        (ProjectTimeId, EquipmentId, Cost_Amount, Cost_IsToman, Description, TenantId, Deleted)
    SELECT 
        pt.Id,
        pe.ItemId,
        pe.Price,
        1,
        pe.Description,
        pe.TenantId,
        0
    FROM [base].[ProjectExpense] pe
    INNER JOIN [base].[ProjectTime] pt ON pt.ProjectId = pe.ProjectId
    WHERE pe.ProjectExpenseType = 1
");

            // 3. ProjectStaff از ProjectExpense (type=3)
            migrationBuilder.Sql(@"
    INSERT INTO [base].[ProjectStaff]
        (ProjectTimeId, StaffUserRoleId, Fee_Amount, Fee_IsToman, TenantId, Deleted)
    SELECT 
        pt.Id,
        pe.ItemId,
        pe.Price,
        1,
        pe.TenantId,
        0
    FROM [base].[ProjectExpense] pe
    INNER JOIN [base].[ProjectTime] pt ON pt.ProjectId = pe.ProjectId
    WHERE pe.ProjectExpenseType = 3
");

            // 4. ProjectPhoto از ProjectFile (type=1) + ستون‌های Project
            migrationBuilder.Sql(@"
    INSERT INTO [base].[ProjectPhoto]
        (ProjectTimeId, DesignerId, Duration, SelectCount, ThemeCount, ShotCount, TenantId, Deleted)
    SELECT 
        pt.Id,
        pf.WorkerId,
        p.PhotographyDuration,
        p.PhotoSelectCount,
        p.PhotoThemeCount,
        p.PhotoShotCount,
        pf.TenantId,
        0
    FROM [base].[ProjectFile] pf
    INNER JOIN [base].[ProjectTime] pt ON pt.ProjectId = pf.ProjectId
    INNER JOIN [base].[Project] p ON p.Id = pf.ProjectId
    WHERE pf.ProjectFileType = 1
");

            // 5. ProjectVideo از ProjectFile (type=2)
            migrationBuilder.Sql(@"
    INSERT INTO [base].[ProjectVideo]
        (ProjectTimeId, EditorId, Title, VideoDuration, VideoLength, TenantId, Deleted)
    SELECT 
        pt.Id,
        pf.WorkerId,
        pf.Title,
        0,
        0,
        pf.TenantId,
        0
    FROM [base].[ProjectFile] pf
    INNER JOIN [base].[ProjectTime] pt ON pt.ProjectId = pf.ProjectId
    WHERE pf.ProjectFileType = 2
");


            migrationBuilder.DropForeignKey(
                name: "FK_CustomerFileReaction_ProjectPhoto_ProjectPhotoId",
                schema: "base",
                table: "CustomerFileReaction");

            migrationBuilder.DropTable(
                name: "ProjectAlbum",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectEquipment",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectPhoto",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectProjectType",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectStaff",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectVideo",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ProjectTime",
                schema: "base");

            migrationBuilder.RenameColumn(
                name: "ProjectPhotoId",
                schema: "base",
                table: "CustomerFileReaction",
                newName: "ProjectFileId");

            migrationBuilder.RenameIndex(
                name: "IX_CustomerFileReaction_ProjectPhotoId",
                schema: "base",
                table: "CustomerFileReaction",
                newName: "IX_CustomerFileReaction_ProjectFileId");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "base",
                table: "Project",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255,
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AlbumDesignerId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AlbumExtraPageCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AlbumPageCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AlbumSizeId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AlbumTypeId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DesignerId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "EditorId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EndDate",
                schema: "base",
                table: "Project",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDateMiladi",
                schema: "base",
                table: "Project",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotoSelectCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotoShotCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotoThemeCount",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhotographyDuration",
                schema: "base",
                table: "Project",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PicturesDirectory",
                schema: "base",
                table: "Project",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "ProjectTypeId",
                schema: "base",
                table: "Project",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "StartDate",
                schema: "base",
                table: "Project",
                type: "char(10)",
                unicode: false,
                fixedLength: true,
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "StartDateMiladi",
                schema: "base",
                table: "Project",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETDATE()");

            migrationBuilder.AddColumn<byte>(
                name: "SubmitStatus",
                schema: "base",
                table: "Project",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<string>(
                name: "VideosDirectory",
                schema: "base",
                table: "Project",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ProjectExpense",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ItemId = table.Column<long>(type: "bigint", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ProjectExpenseType = table.Column<byte>(type: "tinyint", nullable: false),
                    SubTitle = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectExpense", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectExpense_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectExpense_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectFile",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    FileId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ScheduleId = table.Column<long>(type: "bigint", nullable: true),
                    WorkerFileId = table.Column<long>(type: "bigint", nullable: true),
                    WorkerId = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ProjectFileType = table.Column<byte>(type: "tinyint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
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
                        name: "FK_ProjectFile_File_WorkerFileId",
                        column: x => x.WorkerFileId,
                        principalSchema: "base",
                        principalTable: "File",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectFile_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectFile_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectFile_Schedule_ScheduleId",
                        column: x => x.ScheduleId,
                        principalSchema: "base",
                        principalTable: "Schedule",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectFile_User_WorkerId",
                        column: x => x.WorkerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumDesignerId",
                schema: "base",
                table: "Project",
                column: "AlbumDesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumSizeId",
                schema: "base",
                table: "Project",
                column: "AlbumSizeId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_AlbumTypeId",
                schema: "base",
                table: "Project",
                column: "AlbumTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_DesignerId",
                schema: "base",
                table: "Project",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_EditorId",
                schema: "base",
                table: "Project",
                column: "EditorId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_ProjectTypeId",
                schema: "base",
                table: "Project",
                column: "ProjectTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_CreatedById",
                schema: "base",
                table: "ProjectExpense",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_ProjectId",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_CreatedById",
                schema: "base",
                table: "ProjectFile",
                column: "CreatedById");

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
                name: "IX_ProjectFile_ScheduleId",
                schema: "base",
                table: "ProjectFile",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_WorkerFileId",
                schema: "base",
                table: "ProjectFile",
                column: "WorkerFileId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_WorkerId",
                schema: "base",
                table: "ProjectFile",
                column: "WorkerId");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerFileReaction_ProjectFile_ProjectFileId",
                schema: "base",
                table: "CustomerFileReaction",
                column: "ProjectFileId",
                principalSchema: "base",
                principalTable: "ProjectFile",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_AlbumSizeId",
                schema: "base",
                table: "Project",
                column: "AlbumSizeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_AlbumTypeId",
                schema: "base",
                table: "Project",
                column: "AlbumTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_ProjectTypeId",
                schema: "base",
                table: "Project",
                column: "ProjectTypeId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Person_AlbumDesignerId",
                schema: "base",
                table: "Project",
                column: "AlbumDesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Person_DesignerId",
                schema: "base",
                table: "Project",
                column: "DesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Person_EditorId",
                schema: "base",
                table: "Project",
                column: "EditorId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExecutionTeamV1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ReservationPersonnelId",
                schema: "base",
                table: "Schedule",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ExecutionRole",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SystemKey = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    Visible = table.Column<bool>(type: "bit", nullable: false),
                    CommissionEligible = table.Column<bool>(type: "bit", nullable: false),
                    ProjectTypeIds = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionRole", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionRole_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionActivity",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    ExecutionRoleId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectStatusId = table.Column<long>(type: "bigint", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CompletedDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    ActorUserId = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionActivity", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionActivity_ExecutionRole_ExecutionRoleId",
                        column: x => x.ExecutionRoleId,
                        principalSchema: "base",
                        principalTable: "ExecutionRole",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionActivity_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionActivity_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionActivity_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionAssignment",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectTimeId = table.Column<long>(type: "bigint", nullable: false),
                    ExecutionRoleId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    SourceScheduleId = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionAssignment_ExecutionRole_ExecutionRoleId",
                        column: x => x.ExecutionRoleId,
                        principalSchema: "base",
                        principalTable: "ExecutionRole",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionAssignment_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionAssignment_Person_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionAssignment_ProjectTime_ProjectTimeId",
                        column: x => x.ProjectTimeId,
                        principalSchema: "base",
                        principalTable: "ProjectTime",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionAssignment_Schedule_SourceScheduleId",
                        column: x => x.SourceScheduleId,
                        principalSchema: "base",
                        principalTable: "Schedule",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionRoleEligibility",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExecutionRoleId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionRoleEligibility", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionRoleEligibility_ExecutionRole_ExecutionRoleId",
                        column: x => x.ExecutionRoleId,
                        principalSchema: "base",
                        principalTable: "ExecutionRole",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionRoleEligibility_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionRoleEligibility_Person_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionStatusMapping",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectStatusId = table.Column<long>(type: "bigint", nullable: false),
                    ExecutionRoleId = table.Column<long>(type: "bigint", nullable: false),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    ProjectTypeIds = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionStatusMapping", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionStatusMapping_ExecutionRole_ExecutionRoleId",
                        column: x => x.ExecutionRoleId,
                        principalSchema: "base",
                        principalTable: "ExecutionRole",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionStatusMapping_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionStatusMapping_ProjectStatus_ProjectStatusId",
                        column: x => x.ProjectStatusId,
                        principalSchema: "base",
                        principalTable: "ProjectStatus",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionActivityEvent",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExecutionActivityId = table.Column<long>(type: "bigint", nullable: false),
                    ActorUserId = table.Column<long>(type: "bigint", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionActivityEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionActivityEvent_ExecutionActivity_ExecutionActivityId",
                        column: x => x.ExecutionActivityId,
                        principalSchema: "base",
                        principalTable: "ExecutionActivity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExecutionActivityEvent_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionActivityPerformer",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExecutionActivityId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionActivityPerformer", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionActivityPerformer_ExecutionActivity_ExecutionActivityId",
                        column: x => x.ExecutionActivityId,
                        principalSchema: "base",
                        principalTable: "ExecutionActivity",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExecutionActivityPerformer_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExecutionActivityPerformer_Person_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "ShowOnMenu", "Title" },
                values: new object[] { (short)41, "<span class='menu-icon'><i class='fas fa-user-check'></i></span>", "PersonnelPerformance.aspx", 11, true, "گزارش عملکرد پرسنل" });

            migrationBuilder.InsertData(
                schema: "base",
                table: "Page",
                columns: new[] { "Id", "Icon", "Name", "Priority", "Title" },
                values: new object[,]
                {
                    { (short)42, "<span class='menu-icon'><i class='fas fa-percent'></i></span>", "CommissionRules.aspx", 12, "قوانین پورسانت" },
                    { (short)43, "<span class='menu-icon'><i class='fas fa-calculator'></i></span>", "CommissionCalculation.aspx", 13, "محاسبه پورسانت" },
                    { (short)44, "<span class='menu-icon'><i class='fas fa-money-check'></i></span>", "CommissionSettlements.aspx", 14, "تسویه پورسانت" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Schedule_ReservationPersonnelId",
                schema: "base",
                table: "Schedule",
                column: "ReservationPersonnelId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivity_CreatedById",
                schema: "base",
                table: "ExecutionActivity",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivity_ExecutionRoleId",
                schema: "base",
                table: "ExecutionActivity",
                column: "ExecutionRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivity_ProjectId",
                schema: "base",
                table: "ExecutionActivity",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivity_ProjectTimeId",
                schema: "base",
                table: "ExecutionActivity",
                column: "ProjectTimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivity_TenantId_CompletedDate",
                schema: "base",
                table: "ExecutionActivity",
                columns: new[] { "TenantId", "CompletedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivity_TenantId_ProjectTimeId_ExecutionRoleId",
                schema: "base",
                table: "ExecutionActivity",
                columns: new[] { "TenantId", "ProjectTimeId", "ExecutionRoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivityEvent_CreatedById",
                schema: "base",
                table: "ExecutionActivityEvent",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivityEvent_ExecutionActivityId",
                schema: "base",
                table: "ExecutionActivityEvent",
                column: "ExecutionActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivityPerformer_CreatedById",
                schema: "base",
                table: "ExecutionActivityPerformer",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivityPerformer_ExecutionActivityId_UserId",
                schema: "base",
                table: "ExecutionActivityPerformer",
                columns: new[] { "ExecutionActivityId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionActivityPerformer_UserId",
                schema: "base",
                table: "ExecutionActivityPerformer",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAssignment_CreatedById",
                schema: "base",
                table: "ExecutionAssignment",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAssignment_ExecutionRoleId",
                schema: "base",
                table: "ExecutionAssignment",
                column: "ExecutionRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAssignment_ProjectTimeId",
                schema: "base",
                table: "ExecutionAssignment",
                column: "ProjectTimeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAssignment_SourceScheduleId",
                schema: "base",
                table: "ExecutionAssignment",
                column: "SourceScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAssignment_TenantId_ProjectTimeId_ExecutionRoleId_UserId",
                schema: "base",
                table: "ExecutionAssignment",
                columns: new[] { "TenantId", "ProjectTimeId", "ExecutionRoleId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionAssignment_UserId",
                schema: "base",
                table: "ExecutionAssignment",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionRole_CreatedById",
                schema: "base",
                table: "ExecutionRole",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "UX_ExecutionRole_TenantId_Title",
                schema: "base",
                table: "ExecutionRole",
                columns: new[] { "TenantId", "Title" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionRoleEligibility_CreatedById",
                schema: "base",
                table: "ExecutionRoleEligibility",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionRoleEligibility_ExecutionRoleId",
                schema: "base",
                table: "ExecutionRoleEligibility",
                column: "ExecutionRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionRoleEligibility_TenantId_ExecutionRoleId_UserId",
                schema: "base",
                table: "ExecutionRoleEligibility",
                columns: new[] { "TenantId", "ExecutionRoleId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionRoleEligibility_UserId",
                schema: "base",
                table: "ExecutionRoleEligibility",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionStatusMapping_CreatedById",
                schema: "base",
                table: "ExecutionStatusMapping",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionStatusMapping_ExecutionRoleId",
                schema: "base",
                table: "ExecutionStatusMapping",
                column: "ExecutionRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionStatusMapping_ProjectStatusId",
                schema: "base",
                table: "ExecutionStatusMapping",
                column: "ProjectStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionStatusMapping_TenantId_ProjectStatusId_ExecutionRoleId",
                schema: "base",
                table: "ExecutionStatusMapping",
                columns: new[] { "TenantId", "ProjectStatusId", "ExecutionRoleId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Schedule_User_ReservationPersonnelId",
                schema: "base",
                table: "Schedule",
                column: "ReservationPersonnelId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");

            // The three execution responsibilities of every existing studio, inactive: nothing changes until an Admin
            // turns them on. New studios get them from TenantCreatedSeedData.
            migrationBuilder.Sql(@"
INSERT INTO [base].[ExecutionRole]
    (Title, SystemKey, DisplayOrder, Active, Required, Visible, CommissionEligible, Version, CreatedById, TenantId)
SELECT r.Title, r.SystemKey, r.DisplayOrder, 0, 0, 1, 0, 1, 1, t.Id
FROM [base].[Tenant] t
CROSS JOIN (VALUES
    (N'رزرواسیون', 'reservation', 1),
    (N'پذیرش', 'reception', 2),
    (N'انتخاب عکس', 'photo-selection', 3)) r(Title, SystemKey, DisplayOrder)
WHERE NOT EXISTS (SELECT 1 FROM [base].[ExecutionRole] x WHERE x.TenantId = t.Id AND x.SystemKey = r.SystemKey);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedule_User_ReservationPersonnelId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DropTable(
                name: "ExecutionActivityEvent",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ExecutionActivityPerformer",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ExecutionAssignment",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ExecutionRoleEligibility",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ExecutionStatusMapping",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ExecutionActivity",
                schema: "base");

            migrationBuilder.DropTable(
                name: "ExecutionRole",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_Schedule_ReservationPersonnelId",
                schema: "base",
                table: "Schedule");

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)41);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)42);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)43);

            migrationBuilder.DeleteData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)44);

            migrationBuilder.DropColumn(
                name: "ReservationPersonnelId",
                schema: "base",
                table: "Schedule");
        }
    }
}

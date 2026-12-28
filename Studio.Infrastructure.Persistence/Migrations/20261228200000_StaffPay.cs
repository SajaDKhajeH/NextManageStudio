using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffPay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NoPay",
                schema: "base",
                table: "ProjectStaff",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "StaffPayManualAmount",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    Work = table.Column<byte>(type: "tinyint", nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsToman = table.Column<bool>(type: "bit", nullable: false),
                    NoPay = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    RemovedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    RemovedById = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPayManualAmount", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPayManualAmount_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffPayRule",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    Work = table.Column<byte>(type: "tinyint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectTypeId = table.Column<long>(type: "bigint", nullable: true),
                    EffectiveFrom = table.Column<string>(type: "char(10)", nullable: false),
                    Method = table.Column<byte>(type: "tinyint", nullable: false),
                    Unit = table.Column<byte>(type: "tinyint", nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    IsToman = table.Column<bool>(type: "bit", nullable: false),
                    PercentBase = table.Column<byte>(type: "tinyint", nullable: false),
                    EarnWhen = table.Column<byte>(type: "tinyint", nullable: false),
                    ProjectStatusId = table.Column<long>(type: "bigint", nullable: true),
                    TiersJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClipAmountsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    RemovedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    RemovedById = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPayRule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPayRule_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffPaySalary",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    FromMonth = table.Column<string>(type: "char(7)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsToman = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    RemovedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    RemovedById = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPaySalary", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPaySalary_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffPaySalaryRole",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPaySalaryRole", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPaySalaryRole_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffPaySettings",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<string>(type: "char(10)", nullable: false),
                    PhotoDoneStepId = table.Column<long>(type: "bigint", nullable: true),
                    VideoDoneStepId = table.Column<long>(type: "bigint", nullable: true),
                    AlbumDoneStepId = table.Column<long>(type: "bigint", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    UpdatedById = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPaySettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPaySettings_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)42,
                columns: new[] { "Name", "Priority", "Title" },
                values: new object[] { "StaffPayRates.aspx", 13, "نرخ‌های حقوق" });

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)43,
                columns: new[] { "Name", "Priority", "Title" },
                values: new object[] { "StaffPay.aspx", 12, "حقوق پرسنل" });

            migrationBuilder.CreateIndex(
                name: "UX_StaffPayManualAmount_Key",
                schema: "base",
                table: "StaffPayManualAmount",
                columns: new[] { "TenantId", "Work", "SourceId", "RoleId", "UserId" },
                unique: true,
                filter: "[RemovedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StaffPayRule_Key",
                schema: "base",
                table: "StaffPayRule",
                columns: new[] { "TenantId", "RoleId", "Work", "UserId", "ProjectTypeId", "EffectiveFrom" },
                unique: true,
                filter: "[RemovedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StaffPaySalary_Key",
                schema: "base",
                table: "StaffPaySalary",
                columns: new[] { "TenantId", "RoleId", "UserId", "FromMonth" },
                unique: true,
                filter: "[RemovedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StaffPaySalaryRole_Tenant_Role",
                schema: "base",
                table: "StaffPaySalaryRole",
                columns: new[] { "TenantId", "RoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_StaffPaySettings_Tenant",
                schema: "base",
                table: "StaffPaySettings",
                column: "TenantId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffPayManualAmount",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StaffPayRule",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StaffPaySalary",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StaffPaySalaryRole",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StaffPaySettings",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "NoPay",
                schema: "base",
                table: "ProjectStaff");

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)42,
                columns: new[] { "Name", "Priority", "Title" },
                values: new object[] { "CommissionRules.aspx", 12, "قوانین پورسانت" });

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Page",
                keyColumn: "Id",
                keyValue: (short)43,
                columns: new[] { "Name", "Priority", "Title" },
                values: new object[] { "CommissionCalculation.aspx", 13, "محاسبه پورسانت" });
        }
    }
}

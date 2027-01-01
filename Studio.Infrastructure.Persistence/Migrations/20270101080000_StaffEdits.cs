using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffEdits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffEdit",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AtUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    BySupport = table.Column<bool>(type: "bit", nullable: false),
                    Subject = table.Column<byte>(type: "tinyint", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    SubjectId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FamilyId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffEdit", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffEditField",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    StaffEditId = table.Column<long>(type: "bigint", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FromText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ToText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FromAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ToAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffEditField", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffEditField_StaffEdit_StaffEditId",
                        column: x => x.StaffEditId,
                        principalSchema: "base",
                        principalTable: "StaffEdit",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffEdit_TenantId_AtUtc",
                schema: "base",
                table: "StaffEdit",
                columns: new[] { "TenantId", "AtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffEditField_StaffEditId",
                schema: "base",
                table: "StaffEditField",
                column: "StaffEditId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffEditField",
                schema: "base");

            migrationBuilder.DropTable(
                name: "StaffEdit",
                schema: "base");

        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomerFileReaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerFileReaction",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectFileId = table.Column<long>(type: "bigint", nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OverallNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReactionTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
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
                    table.PrimaryKey("PK_CustomerFileReaction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerFileReaction_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CustomerFileReaction_Person_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerFileReaction_ProjectFile_ProjectFileId",
                        column: x => x.ProjectFileId,
                        principalSchema: "base",
                        principalTable: "ProjectFile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerFileReaction_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFileReaction_CreatedById",
                schema: "base",
                table: "CustomerFileReaction",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFileReaction_CustomerId",
                schema: "base",
                table: "CustomerFileReaction",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFileReaction_ProjectFileId",
                schema: "base",
                table: "CustomerFileReaction",
                column: "ProjectFileId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFileReaction_ProjectId",
                schema: "base",
                table: "CustomerFileReaction",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerFileReaction_ProjectId_CustomerId",
                schema: "base",
                table: "CustomerFileReaction",
                columns: new[] { "ProjectId", "CustomerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerFileReaction",
                schema: "base");
        }
    }
}

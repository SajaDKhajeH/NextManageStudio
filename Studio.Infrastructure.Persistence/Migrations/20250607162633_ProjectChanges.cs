using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProjectExpenseType",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectExpense",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId2",
                schema: "base",
                table: "ProjectExpense",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DesginerId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EditorId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: true);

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

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectExpense_Project_ProjectId1",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId1",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectExpense_Project_ProjectId2",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId2",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Person_DesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Person_EditorId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectExpense_Project_ProjectId1",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectExpense_Project_ProjectId2",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropTable(
                name: "ProjectFile",
                schema: "base");

            migrationBuilder.DropTable(
                name: "File",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_ProjectExpense_ProjectId1",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropIndex(
                name: "IX_ProjectExpense_ProjectId2",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropIndex(
                name: "IX_Project_DesignerId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_EditorId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropColumn(
                name: "ProjectId2",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropColumn(
                name: "DesginerId",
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

            migrationBuilder.AddColumn<byte>(
                name: "ProjectExpenseType",
                schema: "base",
                table: "ProjectExpense",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);
        }
    }
}

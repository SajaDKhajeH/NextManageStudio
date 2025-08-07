using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class projectWorkerStep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_StepId",
                schema: "base",
                table: "Project");

            migrationBuilder.RenameColumn(
                name: "StepId",
                schema: "base",
                table: "Project",
                newName: "EditorStepId");

            migrationBuilder.RenameIndex(
                name: "IX_Project_StepId",
                schema: "base",
                table: "Project",
                newName: "IX_Project_EditorStepId");

            migrationBuilder.AddColumn<Guid>(
                name: "DesignerStepId",
                schema: "base",
                table: "Project",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Project_DesignerStepId",
                schema: "base",
                table: "Project",
                column: "DesignerStepId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_DesignerStepId",
                schema: "base",
                table: "Project",
                column: "DesignerStepId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_EditorStepId",
                schema: "base",
                table: "Project",
                column: "EditorStepId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_DesignerStepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropForeignKey(
                name: "FK_Project_Item_EditorStepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_Project_DesignerStepId",
                schema: "base",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "DesignerStepId",
                schema: "base",
                table: "Project");

            migrationBuilder.RenameColumn(
                name: "EditorStepId",
                schema: "base",
                table: "Project",
                newName: "StepId");

            migrationBuilder.RenameIndex(
                name: "IX_Project_EditorStepId",
                schema: "base",
                table: "Project",
                newName: "IX_Project_StepId");

            migrationBuilder.AddForeignKey(
                name: "FK_Project_Item_StepId",
                schema: "base",
                table: "Project",
                column: "StepId",
                principalSchema: "base",
                principalTable: "Item",
                principalColumn: "Id");
        }
    }
}

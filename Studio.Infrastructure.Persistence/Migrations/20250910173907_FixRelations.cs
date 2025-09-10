using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Family_FamilyId1",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceChange_Invoice_InvoiceId1",
                schema: "base",
                table: "InvoiceChange");

            migrationBuilder.DropForeignKey(
                name: "FK_Permission_Page_PageId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectDesc_Project_ProjectId1",
                schema: "base",
                table: "ProjectDesc");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectExpense_Project_ProjectId1",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectFile_Project_ProjectId1",
                schema: "base",
                table: "ProjectFile");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectLog_Project_ProjectId1",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.DropForeignKey(
                name: "FK_Transaction_Family_FamilyId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropForeignKey(
                name: "FK_Transaction_Family_FamilyId1",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropIndex(
                name: "IX_Transaction_FamilyId1",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropIndex(
                name: "IX_ProjectLog_ProjectId1",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.DropIndex(
                name: "IX_ProjectFile_ProjectId1",
                schema: "base",
                table: "ProjectFile");

            migrationBuilder.DropIndex(
                name: "IX_ProjectExpense_ProjectId1",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropIndex(
                name: "IX_ProjectDesc_ProjectId1",
                schema: "base",
                table: "ProjectDesc");

            migrationBuilder.DropIndex(
                name: "IX_ProjectCheckListItem_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropIndex(
                name: "IX_Permission_PageId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceChange_InvoiceId1",
                schema: "base",
                table: "InvoiceChange");

            migrationBuilder.DropIndex(
                name: "IX_Invoice_FamilyId1",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropColumn(
                name: "FamilyId1",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectLog");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectFile");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectExpense");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectDesc");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem");

            migrationBuilder.DropColumn(
                name: "PageId1",
                schema: "base",
                table: "Permission");

            migrationBuilder.DropColumn(
                name: "InvoiceId1",
                schema: "base",
                table: "InvoiceChange");

            migrationBuilder.DropColumn(
                name: "FamilyId1",
                schema: "base",
                table: "Invoice");

            migrationBuilder.AddForeignKey(
                name: "FK_Transaction_Family_FamilyId",
                schema: "base",
                table: "Transaction",
                column: "FamilyId",
                principalSchema: "base",
                principalTable: "Family",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transaction_Family_FamilyId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.AddColumn<long>(
                name: "FamilyId1",
                schema: "base",
                table: "Transaction",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectLog",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectFile",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectExpense",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectDesc",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "PageId1",
                schema: "base",
                table: "Permission",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "InvoiceId1",
                schema: "base",
                table: "InvoiceChange",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FamilyId1",
                schema: "base",
                table: "Invoice",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_FamilyId1",
                schema: "base",
                table: "Transaction",
                column: "FamilyId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectLog_ProjectId1",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectFile_ProjectId1",
                schema: "base",
                table: "ProjectFile",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectExpense_ProjectId1",
                schema: "base",
                table: "ProjectExpense",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectDesc_ProjectId1",
                schema: "base",
                table: "ProjectDesc",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCheckListItem_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_Permission_PageId1",
                schema: "base",
                table: "Permission",
                column: "PageId1");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceChange_InvoiceId1",
                schema: "base",
                table: "InvoiceChange",
                column: "InvoiceId1");

            migrationBuilder.CreateIndex(
                name: "IX_Invoice_FamilyId1",
                schema: "base",
                table: "Invoice",
                column: "FamilyId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Family_FamilyId1",
                schema: "base",
                table: "Invoice",
                column: "FamilyId1",
                principalSchema: "base",
                principalTable: "Family",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceChange_Invoice_InvoiceId1",
                schema: "base",
                table: "InvoiceChange",
                column: "InvoiceId1",
                principalSchema: "base",
                principalTable: "Invoice",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Permission_Page_PageId1",
                schema: "base",
                table: "Permission",
                column: "PageId1",
                principalSchema: "base",
                principalTable: "Page",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectCheckListItem_Project_ProjectId1",
                schema: "base",
                table: "ProjectCheckListItem",
                column: "ProjectId1",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectDesc_Project_ProjectId1",
                schema: "base",
                table: "ProjectDesc",
                column: "ProjectId1",
                principalSchema: "base",
                principalTable: "Project",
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
                name: "FK_ProjectFile_Project_ProjectId1",
                schema: "base",
                table: "ProjectFile",
                column: "ProjectId1",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectLog_Project_ProjectId1",
                schema: "base",
                table: "ProjectLog",
                column: "ProjectId1",
                principalSchema: "base",
                principalTable: "Project",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Transaction_Family_FamilyId",
                schema: "base",
                table: "Transaction",
                column: "FamilyId",
                principalSchema: "base",
                principalTable: "Family",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Transaction_Family_FamilyId1",
                schema: "base",
                table: "Transaction",
                column: "FamilyId1",
                principalSchema: "base",
                principalTable: "Family",
                principalColumn: "Id");
        }
    }
}

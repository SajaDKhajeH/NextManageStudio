using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCheques : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cheque",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: true),
                    ScheduleId = table.Column<long>(type: "bigint", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    CheckNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BranchName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OwnerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DueDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReceivedDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    ReceivedTime = table.Column<string>(type: "char(5)", unicode: false, fixedLength: true, maxLength: 5, nullable: false),
                    PayTypeId = table.Column<long>(type: "bigint", nullable: true),
                    CashBankId = table.Column<long>(type: "bigint", nullable: true),
                    TrackingCode = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    PaymentPurpose = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    ClearedDate = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: true),
                    ClearedTransactionId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_Cheque", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cheque_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheque_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheque_Item_CashBankId",
                        column: x => x.CashBankId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheque_Item_PayTypeId",
                        column: x => x.PayTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheque_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Cheque_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheque_Schedule_ScheduleId",
                        column: x => x.ScheduleId,
                        principalSchema: "base",
                        principalTable: "Schedule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cheque_Transaction_ClearedTransactionId",
                        column: x => x.ClearedTransactionId,
                        principalSchema: "base",
                        principalTable: "Transaction",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChequeHistory",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChequeId = table.Column<long>(type: "bigint", nullable: false),
                    Action = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ChangesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChequeHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChequeHistory_Cheque_ChequeId",
                        column: x => x.ChequeId,
                        principalSchema: "base",
                        principalTable: "Cheque",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChequeHistory_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_CashBankId",
                schema: "base",
                table: "Cheque",
                column: "CashBankId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_CreatedById",
                schema: "base",
                table: "Cheque",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_FamilyId",
                schema: "base",
                table: "Cheque",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_InvoiceId",
                schema: "base",
                table: "Cheque",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_PayTypeId",
                schema: "base",
                table: "Cheque",
                column: "PayTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_ProjectId",
                schema: "base",
                table: "Cheque",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_ScheduleId",
                schema: "base",
                table: "Cheque",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_Tenant_IdempotencyKey",
                schema: "base",
                table: "Cheque",
                columns: new[] { "TenantId", "IdempotencyKey" },
                filter: "[IdempotencyKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Cheque_Tenant_Status_DueDate",
                schema: "base",
                table: "Cheque",
                columns: new[] { "TenantId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "UX_Cheque_ClearedTransactionId",
                schema: "base",
                table: "Cheque",
                column: "ClearedTransactionId",
                unique: true,
                filter: "[ClearedTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChequeHistory_ChequeId",
                schema: "base",
                table: "ChequeHistory",
                column: "ChequeId");

            migrationBuilder.CreateIndex(
                name: "IX_ChequeHistory_CreatedById",
                schema: "base",
                table: "ChequeHistory",
                column: "CreatedById");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChequeHistory",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Cheque",
                schema: "base");
        }
    }
}

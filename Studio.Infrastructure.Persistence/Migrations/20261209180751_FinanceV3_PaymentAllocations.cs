using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FinanceV3_PaymentAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsVoided",
                schema: "base",
                table: "Transaction",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RemainderToCredit",
                schema: "base",
                table: "Transaction",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "VoidOfTransactionId",
                schema: "base",
                table: "Transaction",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoidReason",
                schema: "base",
                table: "Transaction",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "VoidedById",
                schema: "base",
                table: "Transaction",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VoidedTime",
                schema: "base",
                table: "Transaction",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FinancialAuditLog",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Action = table.Column<byte>(type: "tinyint", nullable: false),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: true),
                    TransactionId = table.Column<long>(type: "bigint", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialAuditLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinancialAuditLog_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PaymentAllocation",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentId = table.Column<long>(type: "bigint", nullable: false),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: true),
                    RefundTransactionId = table.Column<long>(type: "bigint", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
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
                    table.PrimaryKey("PK_PaymentAllocation", x => x.Id);
                    table.CheckConstraint("CK_PaymentAllocation_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_PaymentAllocation_Target", "([InvoiceId] IS NOT NULL AND [RefundTransactionId] IS NULL) OR ([InvoiceId] IS NULL AND [RefundTransactionId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_Transaction_PaymentId",
                        column: x => x.PaymentId,
                        principalSchema: "base",
                        principalTable: "Transaction",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_Transaction_RefundTransactionId",
                        column: x => x.RefundTransactionId,
                        principalSchema: "base",
                        principalTable: "Transaction",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_Transaction_VoidOfTransactionId",
                schema: "base",
                table: "Transaction",
                column: "VoidOfTransactionId",
                unique: true,
                filter: "[VoidOfTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialAuditLog_CreatedById",
                schema: "base",
                table: "FinancialAuditLog",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialAuditLog_Tenant_Family",
                schema: "base",
                table: "FinancialAuditLog",
                columns: new[] { "TenantId", "FamilyId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_CreatedById",
                schema: "base",
                table: "PaymentAllocation",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_InvoiceId",
                schema: "base",
                table: "PaymentAllocation",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_PaymentId",
                schema: "base",
                table: "PaymentAllocation",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_RefundTransactionId",
                schema: "base",
                table: "PaymentAllocation",
                column: "RefundTransactionId",
                filter: "[RefundTransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_Tenant_Invoice",
                schema: "base",
                table: "PaymentAllocation",
                columns: new[] { "TenantId", "InvoiceId" },
                filter: "[InvoiceId] IS NOT NULL")
                .Annotation("SqlServer:Include", new[] { "Deleted", "Amount", "PaymentId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_Tenant_Payment",
                schema: "base",
                table: "PaymentAllocation",
                columns: new[] { "TenantId", "PaymentId" })
                .Annotation("SqlServer:Include", new[] { "Deleted", "Amount", "InvoiceId", "RefundTransactionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Transaction_Transaction_VoidOfTransactionId",
                schema: "base",
                table: "Transaction",
                column: "VoidOfTransactionId",
                principalSchema: "base",
                principalTable: "Transaction",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transaction_Transaction_VoidOfTransactionId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropTable(
                name: "FinancialAuditLog",
                schema: "base");

            migrationBuilder.DropTable(
                name: "PaymentAllocation",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "UX_Transaction_VoidOfTransactionId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "IsVoided",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "RemainderToCredit",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "VoidOfTransactionId",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "VoidReason",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "VoidedById",
                schema: "base",
                table: "Transaction");

            migrationBuilder.DropColumn(
                name: "VoidedTime",
                schema: "base",
                table: "Transaction");
        }
    }
}

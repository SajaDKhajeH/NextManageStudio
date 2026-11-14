using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniqueInvoiceNumberPerTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PERSIST-02: numbers reissued by the old interceptor (it ignored soft-deleted invoices) are made unique
            // first. Per duplicate group the live invoice (then the oldest) keeps its number — that is the one printed
            // and sent; the others get new numbers above the tenant's maximum.
            migrationBuilder.Sql(@"
;WITH ranked AS (
    SELECT Id, TenantId,
           ROW_NUMBER() OVER (PARTITION BY TenantId, InvoiceNumber ORDER BY Deleted ASC, Id ASC) AS rn
    FROM [base].[Invoice]
), dup AS (
    SELECT Id, TenantId, ROW_NUMBER() OVER (PARTITION BY TenantId ORDER BY Id) AS seq
    FROM ranked WHERE rn > 1
), mx AS (
    SELECT TenantId, MAX(InvoiceNumber) AS MaxNo FROM [base].[Invoice] GROUP BY TenantId
)
UPDATE i SET i.InvoiceNumber = mx.MaxNo + dup.seq
FROM [base].[Invoice] i
JOIN dup ON dup.Id = i.Id
JOIN mx ON mx.TenantId = i.TenantId;");

            migrationBuilder.CreateIndex(
                name: "UX_Invoice_TenantId_InvoiceNumber",
                schema: "base",
                table: "Invoice",
                columns: new[] { "TenantId", "InvoiceNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Invoice_TenantId_InvoiceNumber",
                schema: "base",
                table: "Invoice");
        }
    }
}

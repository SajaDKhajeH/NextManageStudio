using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ShortUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pay",
                schema: "base");

            migrationBuilder.CreateTable(
                name: "Transaction",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    BedPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    BesPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Date = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    MiladiDate = table.Column<DateTime>(type: "date", nullable: false),
                    PayTypeId = table.Column<long>(type: "bigint", nullable: true),
                    PayRegard = table.Column<byte>(type: "tinyint", nullable: false),
                    CashBankId = table.Column<long>(type: "bigint", nullable: true),
                    TrackingCode = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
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
                    table.PrimaryKey("PK_Transaction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Transaction_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Transaction_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Transaction_Item_CashBankId",
                        column: x => x.CashBankId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Transaction_Item_PayTypeId",
                        column: x => x.PayTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Transaction_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Transaction_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_CashBankId",
                schema: "base",
                table: "Transaction",
                column: "CashBankId");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_CreatedById",
                schema: "base",
                table: "Transaction",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_FamilyId",
                schema: "base",
                table: "Transaction",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_InvoiceId",
                schema: "base",
                table: "Transaction",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_PayTypeId",
                schema: "base",
                table: "Transaction",
                column: "PayTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Transaction_ProjectId",
                schema: "base",
                table: "Transaction",
                column: "ProjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Transaction",
                schema: "base");

            migrationBuilder.CreateTable(
                name: "Pay",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashBankId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: true),
                    PayTypeId = table.Column<long>(type: "bigint", nullable: true),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    BedPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    BesPrice = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    Date = table.Column<string>(type: "char(10)", unicode: false, fixedLength: true, maxLength: 10, nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    MiladiDate = table.Column<DateTime>(type: "date", nullable: false),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    PayRegard = table.Column<byte>(type: "tinyint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    TrackingCode = table.Column<string>(type: "nvarchar(59)", maxLength: 59, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pay_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Pay_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Pay_Item_CashBankId",
                        column: x => x.CashBankId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Pay_Item_PayTypeId",
                        column: x => x.PayTypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Pay_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Pay_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pay_CashBankId",
                schema: "base",
                table: "Pay",
                column: "CashBankId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_CreatedById",
                schema: "base",
                table: "Pay",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_FamilyId",
                schema: "base",
                table: "Pay",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_InvoiceId",
                schema: "base",
                table: "Pay",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_PayTypeId",
                schema: "base",
                table: "Pay",
                column: "PayTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Pay_ProjectId",
                schema: "base",
                table: "Pay",
                column: "ProjectId");
        }
    }
}

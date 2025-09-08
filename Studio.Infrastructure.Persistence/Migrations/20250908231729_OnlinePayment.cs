using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OnlinePayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "TenantId",
                schema: "base",
                table: "ShortUrl",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "OnlinePayment",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Guid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    ProjectId = table.Column<long>(type: "bigint", nullable: true),
                    InvoiceId = table.Column<long>(type: "bigint", nullable: true),
                    ShortUrlId = table.Column<long>(type: "bigint", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    ClientPlatform = table.Column<byte>(type: "tinyint", nullable: false),
                    IsToman = table.Column<bool>(type: "bit", nullable: false),
                    ClientJsonInfo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Code = table.Column<int>(type: "int", nullable: true),
                    Authority = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Fee = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    VerifyTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifySuccess = table.Column<bool>(type: "bit", nullable: false),
                    VerifiedRefId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VerifiedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedSuccess = table.Column<bool>(type: "bit", nullable: false),
                    VerifiedMessage = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ResponseContent = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OnlinePayment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OnlinePayment_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OnlinePayment_Invoice_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "base",
                        principalTable: "Invoice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OnlinePayment_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "base",
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OnlinePayment_ShortUrl_ShortUrlId",
                        column: x => x.ShortUrlId,
                        principalSchema: "base",
                        principalTable: "ShortUrl",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_OnlinePayment_FamilyId",
                schema: "base",
                table: "OnlinePayment",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_OnlinePayment_Guid",
                schema: "base",
                table: "OnlinePayment",
                column: "Guid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OnlinePayment_InvoiceId",
                schema: "base",
                table: "OnlinePayment",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_OnlinePayment_ProjectId",
                schema: "base",
                table: "OnlinePayment",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_OnlinePayment_ShortUrlId",
                schema: "base",
                table: "OnlinePayment",
                column: "ShortUrlId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OnlinePayment",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "base",
                table: "ShortUrl");
        }
    }
}

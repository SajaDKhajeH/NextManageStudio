using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_Sms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SmsBookedText",
                schema: "base",
                table: "SiteProfile",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SmsNewRequestText",
                schema: "base",
                table: "SiteProfile",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SmsReceiptReceivedText",
                schema: "base",
                table: "SiteProfile",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SmsRejectedText",
                schema: "base",
                table: "SiteProfile",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StaffSmsNumbers",
                schema: "base",
                table: "SiteProfile",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SiteSmsOutbox",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    BookingRequestId = table.Column<long>(type: "bigint", nullable: false),
                    Kind = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Mobile = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Text = table.Column<string>(type: "nvarchar(700)", maxLength: 700, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SentUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    LastAttemptUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Canceled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiteSmsOutbox", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SiteSmsOutbox_BookingRequest_BookingRequestId",
                        column: x => x.BookingRequestId,
                        principalSchema: "base",
                        principalTable: "BookingRequest",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SiteSmsOutbox_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_SiteSmsOutbox_Due",
                schema: "base",
                table: "SiteSmsOutbox",
                columns: new[] { "SentUtc", "Canceled", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SiteSmsOutbox_TenantId",
                schema: "base",
                table: "SiteSmsOutbox",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UX_SiteSmsOutbox_Request_Kind_Mobile",
                schema: "base",
                table: "SiteSmsOutbox",
                columns: new[] { "BookingRequestId", "Kind", "Mobile" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiteSmsOutbox",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "SmsBookedText",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "SmsNewRequestText",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "SmsReceiptReceivedText",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "SmsRejectedText",
                schema: "base",
                table: "SiteProfile");

            migrationBuilder.DropColumn(
                name: "StaffSmsNumbers",
                schema: "base",
                table: "SiteProfile");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SupportTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SupportNotificationSetting",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    TelegramChatId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    EitaaChatId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportNotificationSetting", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupportTicket",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ReporterName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ReporterRole = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Expected = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AppVersion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Viewport = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContextJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StatusNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StatusChangedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    StatusChangedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ClosedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportTicket", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportTicket_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SupportTicketAttachment",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupportTicketId = table.Column<long>(type: "bigint", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Size = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportTicketAttachment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportTicketAttachment_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SupportTicketAttachment_SupportTicket_SupportTicketId",
                        column: x => x.SupportTicketId,
                        principalSchema: "base",
                        principalTable: "SupportTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupportTicketOutbox",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    SupportTicketId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    NextAttemptUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    SentUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    AbandonedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    Channel = table.Column<int>(type: "int", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportTicketOutbox", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportTicketOutbox_SupportTicket_SupportTicketId",
                        column: x => x.SupportTicketId,
                        principalSchema: "base",
                        principalTable: "SupportTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicket_CreatedById",
                schema: "base",
                table: "SupportTicket",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicket_Status_CreatedUtc",
                schema: "base",
                table: "SupportTicket",
                columns: new[] { "Status", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicket_TenantId_ClientRequestId",
                schema: "base",
                table: "SupportTicket",
                columns: new[] { "TenantId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicket_TenantId_CreatedById_CreatedUtc",
                schema: "base",
                table: "SupportTicket",
                columns: new[] { "TenantId", "CreatedById", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketAttachment_CreatedById",
                schema: "base",
                table: "SupportTicketAttachment",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketAttachment_SupportTicketId",
                schema: "base",
                table: "SupportTicketAttachment",
                column: "SupportTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketOutbox_NextAttemptUtc",
                schema: "base",
                table: "SupportTicketOutbox",
                column: "NextAttemptUtc",
                filter: "[SentUtc] IS NULL AND [AbandonedUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketOutbox_SupportTicketId",
                schema: "base",
                table: "SupportTicketOutbox",
                column: "SupportTicketId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupportNotificationSetting",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SupportTicketAttachment",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SupportTicketOutbox",
                schema: "base");

            migrationBuilder.DropTable(
                name: "SupportTicket",
                schema: "base");
        }
    }
}

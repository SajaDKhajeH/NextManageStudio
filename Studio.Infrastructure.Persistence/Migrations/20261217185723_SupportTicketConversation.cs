using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SupportTicketConversation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AwaitingSupport",
                schema: "base",
                table: "SupportTicket",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReporterSeenRevision",
                schema: "base",
                table: "SupportTicket",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SupportRevision",
                schema: "base",
                table: "SupportTicket",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SupportTicketMessage",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    SupportTicketId = table.Column<long>(type: "bigint", nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sender = table.Column<int>(type: "int", nullable: false),
                    SenderUserId = table.Column<long>(type: "bigint", nullable: true),
                    SenderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    IsInternal = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportTicketMessage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportTicketMessage_SupportTicket_SupportTicketId",
                        column: x => x.SupportTicketId,
                        principalSchema: "base",
                        principalTable: "SupportTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketMessage_SupportTicketId",
                schema: "base",
                table: "SupportTicketMessage",
                column: "SupportTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketMessage_TenantId_ClientRequestId",
                schema: "base",
                table: "SupportTicketMessage",
                columns: new[] { "TenantId", "ClientRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicketMessage_TenantId_SenderUserId_CreatedUtc",
                schema: "base",
                table: "SupportTicketMessage",
                columns: new[] { "TenantId", "SenderUserId", "CreatedUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupportTicketMessage",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "AwaitingSupport",
                schema: "base",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "ReporterSeenRevision",
                schema: "base",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "SupportRevision",
                schema: "base",
                table: "SupportTicket");
        }
    }
}

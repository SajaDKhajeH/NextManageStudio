using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SecurityAuditEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ActorUserId",
                schema: "base",
                table: "LoginAuditLog",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "EventType",
                schema: "base",
                table: "LoginAuditLog",
                type: "tinyint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActorUserId",
                schema: "base",
                table: "LoginAuditLog");

            migrationBuilder.DropColumn(
                name: "EventType",
                schema: "base",
                table: "LoginAuditLog");
        }
    }
}

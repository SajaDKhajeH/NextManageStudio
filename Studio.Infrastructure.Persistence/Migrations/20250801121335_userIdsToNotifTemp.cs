using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class userIdsToNotifTemp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Person_NotificationTemplate_NotificationTemplateId",
                schema: "base",
                table: "Person");

            migrationBuilder.DropIndex(
                name: "IX_Person_NotificationTemplateId",
                schema: "base",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "NotificationTemplateId",
                schema: "base",
                table: "Person");

            migrationBuilder.CreateTable(
                name: "NotificationTemplateUser",
                schema: "base",
                columns: table => new
                {
                    NotificationTemplatesId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsersId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationTemplateUser", x => new { x.NotificationTemplatesId, x.UsersId });
                    table.ForeignKey(
                        name: "FK_NotificationTemplateUser_NotificationTemplate_NotificationTemplatesId",
                        column: x => x.NotificationTemplatesId,
                        principalSchema: "base",
                        principalTable: "NotificationTemplate",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_NotificationTemplateUser_Person_UsersId",
                        column: x => x.UsersId,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationTemplateUser_UsersId",
                schema: "base",
                table: "NotificationTemplateUser",
                column: "UsersId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationTemplateUser",
                schema: "base");

            migrationBuilder.AddColumn<Guid>(
                name: "NotificationTemplateId",
                schema: "base",
                table: "Person",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "base",
                table: "Person",
                keyColumn: "Id",
                keyValue: new Guid("8d668396-4cab-4f58-964c-d48d764fb8cf"),
                column: "NotificationTemplateId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_Person_NotificationTemplateId",
                schema: "base",
                table: "Person",
                column: "NotificationTemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_Person_NotificationTemplate_NotificationTemplateId",
                schema: "base",
                table: "Person",
                column: "NotificationTemplateId",
                principalSchema: "base",
                principalTable: "NotificationTemplate",
                principalColumn: "Id");
        }
    }
}

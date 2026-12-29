using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Application.Features.Help.Faq;
using Studio.Infrastructure.Persistence.Seed;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Faq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FaqItemId",
                schema: "base",
                table: "SupportTicket",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Kind",
                schema: "base",
                table: "SupportTicket",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<int>(
                name: "ReadFaqItemId",
                schema: "base",
                table: "SupportTicket",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FaqCategory",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaqCategory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FaqItem",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Question = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Keywords = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LinksJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsPopular = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaqItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FaqItem_FaqCategory_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "base",
                        principalTable: "FaqCategory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupportTicket_Kind_AwaitingSupport_Id",
                schema: "base",
                table: "SupportTicket",
                columns: new[] { "Kind", "AwaitingSupport", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_FaqItem_CategoryId",
                schema: "base",
                table: "FaqItem",
                column: "CategoryId");

            // The first questions; a platform admin edits them from here on.
            foreach (var (id, title) in FaqSeed.Categories)
                migrationBuilder.InsertData(schema: "base", table: "FaqCategory",
                    columns: new[] { "Id", "Title", "SortOrder", "IsActive" },
                    values: new object[] { id, title, id, true });
            foreach (var item in FaqSeed.Items)
                migrationBuilder.InsertData(schema: "base", table: "FaqItem",
                    columns: new[] { "Id", "CategoryId", "Question", "Answer", "Keywords", "LinksJson", "IsPopular", "IsActive", "SortOrder", "UpdatedUtc" },
                    values: new object[] { item.Id, item.CategoryId, item.Question, item.Answer, item.Keywords, FaqRules.LinksJson(item.Links),
                        item.IsPopular, true, item.Id, new DateTime(2026, 12, 29) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FaqItem",
                schema: "base");

            migrationBuilder.DropTable(
                name: "FaqCategory",
                schema: "base");

            migrationBuilder.DropIndex(
                name: "IX_SupportTicket_Kind_AwaitingSupport_Id",
                schema: "base",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "FaqItemId",
                schema: "base",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "base",
                table: "SupportTicket");

            migrationBuilder.DropColumn(
                name: "ReadFaqItemId",
                schema: "base",
                table: "SupportTicket");
        }
    }
}

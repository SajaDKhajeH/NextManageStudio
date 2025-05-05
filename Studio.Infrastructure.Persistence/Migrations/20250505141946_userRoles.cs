using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class userRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Email",
                schema: "base",
                table: "User",
                newName: "Tel");

            migrationBuilder.AddColumn<bool>(
                name: "Active",
                schema: "base",
                table: "User",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                schema: "base",
                table: "User",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Desc",
                schema: "base",
                table: "User",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxPercentForSetDiscount",
                schema: "base",
                table: "User",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Mobile",
                schema: "base",
                table: "User",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Role",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Role_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "base",
                        principalTable: "User",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Role_UserId",
                schema: "base",
                table: "Role",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Role",
                schema: "base");

            migrationBuilder.DropColumn(
                name: "Active",
                schema: "base",
                table: "User");

            migrationBuilder.DropColumn(
                name: "Address",
                schema: "base",
                table: "User");

            migrationBuilder.DropColumn(
                name: "Desc",
                schema: "base",
                table: "User");

            migrationBuilder.DropColumn(
                name: "MaxPercentForSetDiscount",
                schema: "base",
                table: "User");

            migrationBuilder.DropColumn(
                name: "Mobile",
                schema: "base",
                table: "User");

            migrationBuilder.RenameColumn(
                name: "Tel",
                schema: "base",
                table: "User",
                newName: "Email");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class person : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_User_DesignerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_User_PhotographerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Role_User_UserId",
                schema: "base",
                table: "Role");

            migrationBuilder.DropPrimaryKey(
                name: "PK_User",
                schema: "base",
                table: "User");

            migrationBuilder.RenameTable(
                name: "User",
                schema: "base",
                newName: "Person",
                newSchema: "base");

            migrationBuilder.AlterColumn<Guid>(
                name: "TypePhotographyId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "PhotographerId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                schema: "base",
                table: "Person",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Password",
                schema: "base",
                table: "Person",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Mobile",
                schema: "base",
                table: "Person",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BirthDate",
                schema: "base",
                table: "Person",
                type: "nchar(10)",
                fixedLength: true,
                maxLength: 10,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "Active",
                schema: "base",
                table: "Person",
                type: "bit",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AddColumn<string>(
                name: "Discriminator",
                schema: "base",
                table: "Person",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Person",
                schema: "base",
                table: "Person",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Person_DesignerId",
                schema: "base",
                table: "Invoice",
                column: "DesignerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_Person_PhotographerId",
                schema: "base",
                table: "Invoice",
                column: "PhotographerId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Role_Person_UserId",
                schema: "base",
                table: "Role",
                column: "UserId",
                principalSchema: "base",
                principalTable: "Person",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Person_DesignerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoice_Person_PhotographerId",
                schema: "base",
                table: "Invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_Role_Person_UserId",
                schema: "base",
                table: "Role");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Person",
                schema: "base",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "Discriminator",
                schema: "base",
                table: "Person");

            migrationBuilder.RenameTable(
                name: "Person",
                schema: "base",
                newName: "User",
                newSchema: "base");

            migrationBuilder.AlterColumn<Guid>(
                name: "TypePhotographyId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PhotographerId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DesignerId",
                schema: "base",
                table: "Invoice",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                schema: "base",
                table: "User",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Password",
                schema: "base",
                table: "User",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Mobile",
                schema: "base",
                table: "User",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldDefaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "BirthDate",
                schema: "base",
                table: "User",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nchar(10)",
                oldFixedLength: true,
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<bool>(
                name: "Active",
                schema: "base",
                table: "User",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_User",
                schema: "base",
                table: "User",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_User_DesignerId",
                schema: "base",
                table: "Invoice",
                column: "DesignerId",
                principalSchema: "base",
                principalTable: "User",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoice_User_PhotographerId",
                schema: "base",
                table: "Invoice",
                column: "PhotographerId",
                principalSchema: "base",
                principalTable: "User",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Role_User_UserId",
                schema: "base",
                table: "Role",
                column: "UserId",
                principalSchema: "base",
                principalTable: "User",
                principalColumn: "Id");
        }
    }
}

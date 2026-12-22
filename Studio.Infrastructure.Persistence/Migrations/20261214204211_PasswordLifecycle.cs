using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PasswordLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                schema: "base",
                table: "Person",
                type: "bit",
                nullable: true,
                defaultValue: false);

            // Adding a nullable column leaves existing rows NULL; they are filled here. A value shorter than any Identity
            // hash (68 characters) is a password still stored in clear text, which has to be replaced (AUTH 3).
            // EXEC: the column does not exist yet when an idempotent script is compiled.
            migrationBuilder.Sql(@"EXEC(N'UPDATE [base].[Person]
                SET [MustChangePassword] = CASE WHEN [Password] <> N'''' AND LEN([Password]) < 68 THEN 1 ELSE 0 END
                WHERE [Discriminator] = N''User''');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                schema: "base",
                table: "Person");
        }
    }
}

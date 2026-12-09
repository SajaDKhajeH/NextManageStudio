using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNoteItemKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nullable first: existing rows must get their key before the unique index exists.
            migrationBuilder.AddColumn<Guid>(
                name: "Key",
                schema: "base",
                table: "ReleaseNoteItem",
                type: "uniqueidentifier",
                nullable: true);

            // The 14 drafts of ReleaseNotes_20261209 were inserted before keys existed. Give them the keys AddKeyed would have
            // produced, so stage and production agree. Matched by the original title; a title edited on stage falls back to the
            // position the migration gave it.
            var drafts = new (int Order, string Title)[]
            {
                (1, "صفحه تازه‌های سامانه"),
                (2, "تعداد نوبت‌های سالن"),
                (3, "طراحی تازه مدیریت کالا"),
                (4, "بهبود نمایش جدول‌ها"),
                (5, "پیش‌فرض‌های جداگانه برای بیعانه و بدهی"),
                (6, "ثبت پروژه از روی نوبت‌ها"),
                (7, "نمایش نوبت‌های کنسل‌شده"),
                (8, "طریقه نوبت‌گیری و حداقل تعداد عکس"),
                (9, "مدت زمان هر تایم پروژه"),
                (10, "ظاهر مرتب‌تر و خطاهای واضح‌تر"),
                (11, "حفظ اطلاعات ذخیره‌نشده"),
                (12, "مرتب‌سازی با کشیدن و رها کردن"),
                (13, "سرعت بیشتر در نمایش پروژه‌ها"),
                (14, "اصلاح فیلتر تاریخ و بدون مسئول")
            };
            var day = new DateTime(2026, 12, 9);
            foreach (var byTitle in new[] { true, false }) // all title matches first, then positions for the edited ones
            {
                foreach (var (order, title) in drafts)
                {
                    var key = ReleaseNoteDrafts.KeyFor(day, title);
                    var match = byTitle ? $"i.Title = N'{title}'" : $"i.SortOrder = {order}";
                    migrationBuilder.Sql($"""
                        UPDATE i SET [Key] = '{key}'
                        FROM base.ReleaseNoteItem i JOIN base.ReleaseNote n ON n.Id = i.ReleaseNoteId
                        WHERE n.ReleaseDate = '20261209' AND i.[Key] IS NULL AND {match}
                          AND NOT EXISTS (SELECT 1 FROM base.ReleaseNoteItem x WHERE x.[Key] = '{key}');
                        """);
                }
            }
            migrationBuilder.Sql("UPDATE base.ReleaseNoteItem SET [Key] = NEWID() WHERE [Key] IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "Key",
                schema: "base",
                table: "ReleaseNoteItem",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReleaseNoteItem_Key",
                schema: "base",
                table: "ReleaseNoteItem",
                column: "Key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ReleaseNoteItem_Key",
                schema: "base",
                table: "ReleaseNoteItem");

            migrationBuilder.DropColumn(
                name: "Key",
                schema: "base",
                table: "ReleaseNoteItem");
        }
    }
}

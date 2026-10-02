using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Track",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    TypeId = table.Column<long>(type: "bigint", nullable: false),
                    IsCaseClosed = table.Column<bool>(type: "bit", nullable: false),
                    CloseSuccess = table.Column<bool>(type: "bit", nullable: false),
                    CloseReasonId = table.Column<long>(type: "bigint", nullable: true),
                    ClosedTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedById = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Track", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Track_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Track_Item_CloseReasonId",
                        column: x => x.CloseReasonId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Track_Item_TypeId",
                        column: x => x.TypeId,
                        principalSchema: "base",
                        principalTable: "Item",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Track_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Track_User_ClosedById",
                        column: x => x.ClosedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TrackDetail",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TrackId = table.Column<long>(type: "bigint", nullable: false),
                    Desc = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Date = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MiladiDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Time = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    NextDate = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    NextMiladiDate = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    NextTime = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: true),
                    NextTrackById = table.Column<long>(type: "bigint", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    ModifiedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ModifiedById = table.Column<long>(type: "bigint", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedById = table.Column<long>(type: "bigint", nullable: true),
                    DeletedTime = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrackDetail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrackDetail_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TrackDetail_Track_TrackId",
                        column: x => x.TrackId,
                        principalSchema: "base",
                        principalTable: "Track",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TrackDetail_User_NextTrackById",
                        column: x => x.NextTrackById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Track_ClosedById",
                schema: "base",
                table: "Track",
                column: "ClosedById");

            migrationBuilder.CreateIndex(
                name: "IX_Track_CloseReasonId",
                schema: "base",
                table: "Track",
                column: "CloseReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_Track_CreatedById",
                schema: "base",
                table: "Track",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Track_FamilyId",
                schema: "base",
                table: "Track",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Track_IsCaseClosed",
                schema: "base",
                table: "Track",
                column: "IsCaseClosed");

            migrationBuilder.CreateIndex(
                name: "IX_Track_TypeId",
                schema: "base",
                table: "Track",
                column: "TypeId");

            migrationBuilder.CreateIndex(
                name: "IX_TrackDetail_CreatedById",
                schema: "base",
                table: "TrackDetail",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_TrackDetail_NextMiladiDate",
                schema: "base",
                table: "TrackDetail",
                column: "NextMiladiDate");

            migrationBuilder.CreateIndex(
                name: "IX_TrackDetail_NextTrackById",
                schema: "base",
                table: "TrackDetail",
                column: "NextTrackById");

            migrationBuilder.CreateIndex(
                name: "IX_TrackDetail_TrackId",
                schema: "base",
                table: "TrackDetail",
                column: "TrackId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TrackDetail",
                schema: "base");

            migrationBuilder.DropTable(
                name: "Track",
                schema: "base");
        }
    }
}

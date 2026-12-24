using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Site_BookingRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BookingRequest",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    PublicCode = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    ClientRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Mobile = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    HallId = table.Column<long>(type: "bigint", nullable: false),
                    PhotoTopicId = table.Column<long>(type: "bigint", nullable: false),
                    Date = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MiladiDate = table.Column<DateTime>(type: "date", nullable: false),
                    Time = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "time(0)", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SubmittedUtc = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    PaymentMethod = table.Column<byte>(type: "tinyint", nullable: true),
                    DiscoveryMethodId = table.Column<long>(type: "bigint", nullable: true),
                    PeopleJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FamilyId = table.Column<long>(type: "bigint", nullable: true),
                    ScheduleId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingRequest", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingRequest_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BookingRequest_Schedule_ScheduleId",
                        column: x => x.ScheduleId,
                        principalSchema: "base",
                        principalTable: "Schedule",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BookingRequest_Tenant_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "base",
                        principalTable: "Tenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequest_FamilyId",
                schema: "base",
                table: "BookingRequest",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequest_Held",
                schema: "base",
                table: "BookingRequest",
                columns: new[] { "TenantId", "HallId", "MiladiDate" },
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequest_Mobile",
                schema: "base",
                table: "BookingRequest",
                columns: new[] { "TenantId", "Mobile", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequest_ScheduleId",
                schema: "base",
                table: "BookingRequest",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRequest_Status_Expires",
                schema: "base",
                table: "BookingRequest",
                columns: new[] { "TenantId", "Status", "ExpiresUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_BookingRequest_Tenant_ClientRequest",
                schema: "base",
                table: "BookingRequest",
                columns: new[] { "TenantId", "ClientRequestId" },
                unique: true,
                filter: "[ClientRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_BookingRequest_Tenant_Code",
                schema: "base",
                table: "BookingRequest",
                columns: new[] { "TenantId", "PublicCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingRequest",
                schema: "base");
        }
    }
}

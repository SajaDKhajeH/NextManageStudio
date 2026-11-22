using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoyaltyClub : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoyaltyAccount",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    CreditBalance = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    PointsBalance = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_LoyaltyAccount", x => x.Id);
                    table.CheckConstraint("CK_LoyaltyAccount_Credit_NonNegative", "[CreditBalance] >= 0");
                    table.CheckConstraint("CK_LoyaltyAccount_Points_NonNegative", "[PointsBalance] >= 0");
                    table.ForeignKey(
                        name: "FK_LoyaltyAccount_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoyaltyAccount_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyCampaign",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Event = table.Column<byte>(type: "tinyint", nullable: false),
                    Target = table.Column<byte>(type: "tinyint", nullable: false),
                    RewardCredit = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    RewardPoints = table.Column<int>(type: "int", nullable: false),
                    RewardCouponPercent = table.Column<byte>(type: "tinyint", nullable: false),
                    ExpiryDays = table.Column<int>(type: "int", nullable: false),
                    MinAmount = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Budget = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UsedCount = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_LoyaltyCampaign", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltyCampaign_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyLedgerEntry",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FamilyId = table.Column<long>(type: "bigint", nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    Action = table.Column<byte>(type: "tinyint", nullable: false),
                    Value = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyLedgerEntry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltyLedgerEntry_Family_FamilyId",
                        column: x => x.FamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoyaltyLedgerEntry_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LoyaltyReferral",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReferrerFamilyId = table.Column<long>(type: "bigint", nullable: false),
                    ReferredFamilyId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "GETDATE()"),
                    CreatedById = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoyaltyReferral", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltyReferral_Family_ReferredFamilyId",
                        column: x => x.ReferredFamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoyaltyReferral_Family_ReferrerFamilyId",
                        column: x => x.ReferrerFamilyId,
                        principalSchema: "base",
                        principalTable: "Family",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoyaltyReferral_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LoyaltySettings",
                schema: "base",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreditEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CouponEnabled = table.Column<bool>(type: "bit", nullable: false),
                    PointsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    Stacking = table.Column<bool>(type: "bit", nullable: false),
                    OnlySettled = table.Column<bool>(type: "bit", nullable: false),
                    SmsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    DefaultExpiryDays = table.Column<int>(type: "int", nullable: false),
                    MinAmount = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    PointRatio = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    PointValue = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    SmsAward = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SmsExpire = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SmsWelcome = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_LoyaltySettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoyaltySettings_Person_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "base",
                        principalTable: "Person",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyAccount_CreatedById",
                schema: "base",
                table: "LoyaltyAccount",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyAccount_FamilyId",
                schema: "base",
                table: "LoyaltyAccount",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "UX_LoyaltyAccount_Tenant_Family",
                schema: "base",
                table: "LoyaltyAccount",
                columns: new[] { "TenantId", "FamilyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyCampaign_CreatedById",
                schema: "base",
                table: "LoyaltyCampaign",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyCampaign_Tenant_Active",
                schema: "base",
                table: "LoyaltyCampaign",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedger_Tenant_Family",
                schema: "base",
                table: "LoyaltyLedgerEntry",
                columns: new[] { "TenantId", "FamilyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedger_Tenant_Id",
                schema: "base",
                table: "LoyaltyLedgerEntry",
                columns: new[] { "TenantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedgerEntry_CreatedById",
                schema: "base",
                table: "LoyaltyLedgerEntry",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyLedgerEntry_FamilyId",
                schema: "base",
                table: "LoyaltyLedgerEntry",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyReferral_CreatedById",
                schema: "base",
                table: "LoyaltyReferral",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyReferral_ReferredFamilyId",
                schema: "base",
                table: "LoyaltyReferral",
                column: "ReferredFamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyReferral_ReferrerFamilyId",
                schema: "base",
                table: "LoyaltyReferral",
                column: "ReferrerFamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltyReferral_Tenant_Referrer",
                schema: "base",
                table: "LoyaltyReferral",
                columns: new[] { "TenantId", "ReferrerFamilyId" });

            migrationBuilder.CreateIndex(
                name: "UX_LoyaltyReferral_Tenant_Referred",
                schema: "base",
                table: "LoyaltyReferral",
                columns: new[] { "TenantId", "ReferredFamilyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoyaltySettings_CreatedById",
                schema: "base",
                table: "LoyaltySettings",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "UX_LoyaltySettings_Tenant",
                schema: "base",
                table: "LoyaltySettings",
                column: "TenantId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoyaltyAccount",
                schema: "base");

            migrationBuilder.DropTable(
                name: "LoyaltyCampaign",
                schema: "base");

            migrationBuilder.DropTable(
                name: "LoyaltyLedgerEntry",
                schema: "base");

            migrationBuilder.DropTable(
                name: "LoyaltyReferral",
                schema: "base");

            migrationBuilder.DropTable(
                name: "LoyaltySettings",
                schema: "base");
        }
    }
}

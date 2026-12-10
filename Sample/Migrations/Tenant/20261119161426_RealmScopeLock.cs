using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class RealmScopeLock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "org");

            migrationBuilder.EnsureSchema(
                name: "public");

            migrationBuilder.CreateTable(
                name: "org_profile",
                schema: "public",
                columns: table => new
                {
                    OwnerType = table.Column<int>(type: "integer", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Address = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Fax = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    Website = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    LogoUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Representative = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    RepresentativeTitle = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    BankAccount = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    BankName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    Province = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    PaymentCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    LegalRepPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LegalRepDob = table.Column<DateOnly>(type: "date", nullable: true),
                    LegalRepPassport = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IdentityCard = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UseIdentityCard = table.Column<bool>(type: "boolean", nullable: false),
                    LegalRepGender = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_org_profile", x => new { x.OwnerType, x.OwnerId });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "org_profile",
                schema: "public");

            migrationBuilder.CreateTable(
                name: "org",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    TaxCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_org", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_org_ParentId",
                table: "org",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_org_TenantId_Code",
                table: "org",
                columns: new[] { "TenantId", "Code" },
                unique: true);
        }
    }
}

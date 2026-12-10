using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations.Master
{
    /// <inheritdoc />
    public partial class RealmScopeLock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LockLevel",
                table: "tenant",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Tenant đã vô hiệu hoá giữ nguyên trạng thái: IsActive = false ⇒ khoá đọc-ghi (2) — ADR 2026-11-19 D4.
            migrationBuilder.Sql("UPDATE \"tenant\" SET \"LockLevel\" = 2 WHERE NOT \"IsActive\";");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "tenant");

            migrationBuilder.CreateTable(
                name: "org",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    LockLevel = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    TaxCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "org");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "tenant",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // Khoá đọc-ghi ⇒ vô hiệu hoá; khoá ghi không có tương đương cũ nên coi là còn hoạt động.
            migrationBuilder.Sql("UPDATE \"tenant\" SET \"IsActive\" = (\"LockLevel\" <> 2);");

            migrationBuilder.DropColumn(
                name: "LockLevel",
                table: "tenant");
        }
    }
}

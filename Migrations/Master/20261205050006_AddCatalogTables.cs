using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations.Master
{
    /// <inheritdoc />
    public partial class AddCatalogTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_setting_TenantId_Group",
                table: "setting");

            migrationBuilder.DropIndex(
                name: "IX_setting_TenantId_Key",
                table: "setting");

            migrationBuilder.AddColumn<Guid>(
                name: "OrgId",
                table: "setting",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "catalog_group",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    org_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parent_group_code = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_system = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_group", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "catalog_item",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_code = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    org_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parent_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parent_in_group_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    is_hidden = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_system = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_item", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_setting_TenantId_OrgId_Group",
                table: "setting",
                columns: new[] { "TenantId", "OrgId", "Group" });

            migrationBuilder.CreateIndex(
                name: "IX_setting_TenantId_OrgId_Key",
                table: "setting",
                columns: new[] { "TenantId", "OrgId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_catalog_group_code_org",
                table: "catalog_group",
                columns: new[] { "code", "tenant_id", "org_id" },
                unique: true,
                filter: "org_id IS NOT NULL AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_group_code_system",
                table: "catalog_group",
                column: "code",
                unique: true,
                filter: "tenant_id IS NULL AND org_id IS NULL AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_group_code_tenant",
                table: "catalog_group",
                columns: new[] { "code", "tenant_id" },
                unique: true,
                filter: "org_id IS NULL AND tenant_id IS NOT NULL AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_item_group_code_org",
                table: "catalog_item",
                columns: new[] { "group_code", "code", "tenant_id", "org_id" },
                unique: true,
                filter: "org_id IS NOT NULL AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_item_group_code_system",
                table: "catalog_item",
                columns: new[] { "group_code", "code" },
                unique: true,
                filter: "tenant_id IS NULL AND org_id IS NULL AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_item_group_code_tenant",
                table: "catalog_item",
                columns: new[] { "group_code", "code", "tenant_id" },
                unique: true,
                filter: "org_id IS NULL AND tenant_id IS NOT NULL AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_item_parent_in_group",
                table: "catalog_item",
                column: "parent_in_group_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_item_parent_item",
                table: "catalog_item",
                column: "parent_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_catalog_item_scope",
                table: "catalog_item",
                columns: new[] { "group_code", "tenant_id", "org_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "catalog_group");

            migrationBuilder.DropTable(
                name: "catalog_item");

            migrationBuilder.DropIndex(
                name: "IX_setting_TenantId_OrgId_Group",
                table: "setting");

            migrationBuilder.DropIndex(
                name: "IX_setting_TenantId_OrgId_Key",
                table: "setting");

            migrationBuilder.DropColumn(
                name: "OrgId",
                table: "setting");

            migrationBuilder.CreateIndex(
                name: "IX_setting_TenantId_Group",
                table: "setting",
                columns: new[] { "TenantId", "Group" });

            migrationBuilder.CreateIndex(
                name: "IX_setting_TenantId_Key",
                table: "setting",
                columns: new[] { "TenantId", "Key" },
                unique: true);
        }
    }
}

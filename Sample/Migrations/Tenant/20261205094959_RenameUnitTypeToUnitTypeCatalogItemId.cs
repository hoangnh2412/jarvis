using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class RenameUnitTypeToUnitTypeCatalogItemId : Migration
    {
        // Known seed GUIDs from CatalogSeedData for UNIT_TYPE group.
        private static readonly Guid UtPhongId = new("b0000000-0000-0000-0005-000000000001");

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add new uuid column with a temporary default.
            migrationBuilder.AddColumn<Guid>(
                name: "UnitTypeCatalogItemId",
                table: "org_structure_unit",
                type: "uuid",
                nullable: false,
                defaultValue: UtPhongId);

            // 2. Map existing string codes to known catalog item GUIDs (UNIT_TYPE seed data).
            //    Master DB and Tenant DB may be separate, so hardcode the seed IDs.
            migrationBuilder.Sql("""
                UPDATE org_structure_unit SET "UnitTypeCatalogItemId" =
                  CASE "UnitType"
                    WHEN 'PHONG' THEN 'b0000000-0000-0000-0005-000000000001'::uuid
                    WHEN 'BAN'   THEN 'b0000000-0000-0000-0005-000000000002'::uuid
                    WHEN 'NHOM'  THEN 'b0000000-0000-0000-0005-000000000003'::uuid
                    WHEN 'BP'    THEN 'b0000000-0000-0000-0005-000000000004'::uuid
                    ELSE 'b0000000-0000-0000-0005-000000000001'::uuid
                  END;
                """);

            // 3. Drop old string column.
            migrationBuilder.DropColumn(
                name: "UnitType",
                table: "org_structure_unit");

            // 4. Remove the temporary default.
            migrationBuilder.AlterColumn<Guid>(
                name: "UnitTypeCatalogItemId",
                table: "org_structure_unit",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldDefaultValue: UtPhongId);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UnitType",
                table: "org_structure_unit",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Best-effort reverse mapping.
            migrationBuilder.Sql("""
                UPDATE org_structure_unit SET "UnitType" =
                  CASE "UnitTypeCatalogItemId"
                    WHEN 'b0000000-0000-0000-0005-000000000001'::uuid THEN 'PHONG'
                    WHEN 'b0000000-0000-0000-0005-000000000002'::uuid THEN 'BAN'
                    WHEN 'b0000000-0000-0000-0005-000000000003'::uuid THEN 'NHOM'
                    WHEN 'b0000000-0000-0000-0005-000000000004'::uuid THEN 'BP'
                    ELSE 'PHONG'
                  END;
                """);

            migrationBuilder.DropColumn(
                name: "UnitTypeCatalogItemId",
                table: "org_structure_unit");
        }
    }
}

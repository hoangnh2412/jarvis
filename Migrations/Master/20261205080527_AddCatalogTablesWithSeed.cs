using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sample.Migrations.Master
{
    /// <inheritdoc />
    public partial class AddCatalogTablesWithSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "catalog_group",
                columns: new[] { "id", "code", "created_at", "created_by", "is_system", "metadata", "name", "org_id", "parent_group_code", "sort_order", "tenant_id", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { new Guid("a0000000-0000-0000-0000-000000000001"), "JOB_TITLE", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, "Chức danh", null, null, 1, null, null, null },
                    { new Guid("a0000000-0000-0000-0000-000000000002"), "JOB_POSITION", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, "Chức vụ", null, null, 2, null, null, null },
                    { new Guid("a0000000-0000-0000-0000-000000000003"), "JOB_GRADE", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, "Ngạch", null, null, 3, null, null, null },
                    { new Guid("a0000000-0000-0000-0000-000000000004"), "JOB_STEP", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, "Bậc", null, "JOB_GRADE", 4, null, null, null },
                    { new Guid("a0000000-0000-0000-0000-000000000005"), "UNIT_TYPE", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, true, null, "Loại đơn vị", null, null, 5, null, null, null }
                });

            migrationBuilder.InsertData(
                table: "catalog_item",
                columns: new[] { "id", "code", "created_at", "created_by", "group_code", "is_active", "is_system", "metadata", "name", "org_id", "parent_in_group_item_id", "parent_item_id", "sort_order", "tenant_id", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { new Guid("b0000000-0000-0000-0001-000000000001"), "KS", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_TITLE", true, true, null, "Kỹ sư", null, null, null, 1, null, null, null },
                    { new Guid("b0000000-0000-0000-0001-000000000002"), "KTV", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_TITLE", true, true, null, "Kế toán viên", null, null, null, 2, null, null, null },
                    { new Guid("b0000000-0000-0000-0001-000000000003"), "CN", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_TITLE", true, true, null, "Cử nhân", null, null, null, 3, null, null, null },
                    { new Guid("b0000000-0000-0000-0002-000000000001"), "TGD", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_POSITION", true, true, null, "Tổng giám đốc", null, null, null, 1, null, null, null },
                    { new Guid("b0000000-0000-0000-0002-000000000002"), "GD", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_POSITION", true, true, null, "Giám đốc", null, new Guid("b0000000-0000-0000-0002-000000000001"), null, 2, null, null, null },
                    { new Guid("b0000000-0000-0000-0002-000000000003"), "PGD", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_POSITION", true, true, null, "Phó giám đốc", null, new Guid("b0000000-0000-0000-0002-000000000002"), null, 3, null, null, null },
                    { new Guid("b0000000-0000-0000-0002-000000000004"), "TP", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_POSITION", true, true, null, "Trưởng phòng", null, new Guid("b0000000-0000-0000-0002-000000000001"), null, 4, null, null, null },
                    { new Guid("b0000000-0000-0000-0002-000000000005"), "PP", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_POSITION", true, true, null, "Phó phòng", null, new Guid("b0000000-0000-0000-0002-000000000004"), null, 5, null, null, null },
                    { new Guid("b0000000-0000-0000-0002-000000000006"), "NV", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_POSITION", true, true, null, "Nhân viên", null, null, null, 6, null, null, null },
                    { new Guid("b0000000-0000-0000-0003-000000000001"), "G1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_GRADE", true, true, null, "Ngạch 1", null, null, null, 1, null, null, null },
                    { new Guid("b0000000-0000-0000-0003-000000000002"), "G2", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_GRADE", true, true, null, "Ngạch 2", null, null, null, 2, null, null, null },
                    { new Guid("b0000000-0000-0000-0003-000000000003"), "G3", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_GRADE", true, true, null, "Ngạch 3", null, null, null, 3, null, null, null },
                    { new Guid("b0000000-0000-0000-0004-000000000001"), "G1B1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_STEP", true, true, null, "Ngạch 1 — Bậc 1", null, null, new Guid("b0000000-0000-0000-0003-000000000001"), 1, null, null, null },
                    { new Guid("b0000000-0000-0000-0004-000000000002"), "G1B2", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_STEP", true, true, null, "Ngạch 1 — Bậc 2", null, null, new Guid("b0000000-0000-0000-0003-000000000001"), 2, null, null, null },
                    { new Guid("b0000000-0000-0000-0004-000000000003"), "G2B1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_STEP", true, true, null, "Ngạch 2 — Bậc 1", null, null, new Guid("b0000000-0000-0000-0003-000000000002"), 3, null, null, null },
                    { new Guid("b0000000-0000-0000-0004-000000000004"), "G3B1", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "JOB_STEP", true, true, null, "Ngạch 3 — Bậc 1", null, null, new Guid("b0000000-0000-0000-0003-000000000003"), 4, null, null, null },
                    { new Guid("b0000000-0000-0000-0005-000000000001"), "PHONG", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "UNIT_TYPE", true, true, null, "Phòng", null, null, null, 1, null, null, null },
                    { new Guid("b0000000-0000-0000-0005-000000000002"), "BAN", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "UNIT_TYPE", true, true, null, "Ban", null, null, null, 2, null, null, null },
                    { new Guid("b0000000-0000-0000-0005-000000000003"), "NHOM", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "UNIT_TYPE", true, true, null, "Nhóm", null, null, null, 3, null, null, null },
                    { new Guid("b0000000-0000-0000-0005-000000000004"), "BP", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "UNIT_TYPE", true, true, null, "Bộ phận", null, null, null, 4, null, null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "catalog_group",
                keyColumn: "id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                table: "catalog_group",
                keyColumn: "id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                table: "catalog_group",
                keyColumn: "id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                table: "catalog_group",
                keyColumn: "id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                table: "catalog_group",
                keyColumn: "id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0001-000000000001"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0001-000000000002"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0001-000000000003"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0002-000000000001"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0002-000000000002"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0002-000000000003"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0002-000000000004"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0002-000000000005"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0002-000000000006"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0003-000000000001"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0003-000000000002"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0003-000000000003"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0004-000000000001"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0004-000000000002"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0004-000000000003"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0004-000000000004"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0005-000000000001"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0005-000000000002"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0005-000000000003"));

            migrationBuilder.DeleteData(
                table: "catalog_item",
                keyColumn: "id",
                keyValue: new Guid("b0000000-0000-0000-0005-000000000004"));
        }
    }
}

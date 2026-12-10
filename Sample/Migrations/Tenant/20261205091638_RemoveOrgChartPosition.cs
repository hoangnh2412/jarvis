using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class RemoveOrgChartPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "org_structure_position");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "org_structure_position",
                columns: table => new
                {
                    Id = table.Column<System.Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    JobTitleId = table.Column<System.Guid>(type: "uuid", nullable: true),
                    OrganizationalUnitId = table.Column<System.Guid>(type: "uuid", nullable: false),
                    OrgId = table.Column<System.Guid>(type: "uuid", nullable: false),
                    ReportsToPositionId = table.Column<System.Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_org_structure_position", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_org_structure_position_OrganizationalUnitId",
                table: "org_structure_position",
                column: "OrganizationalUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_org_structure_position_ReportsToPositionId",
                table: "org_structure_position",
                column: "ReportsToPositionId");
        }
    }
}

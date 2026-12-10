using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sample.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class BusinessProfileRefactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_org_profile",
                schema: "public",
                table: "org_profile");

            migrationBuilder.RenameColumn(
                name: "LegalEntityId",
                table: "org_structure_unit",
                newName: "BusinessProfileId");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                schema: "public",
                table: "org_profile",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedBy",
                schema: "public",
                table: "org_profile",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "OrgId",
                schema: "public",
                table: "org_profile",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxCode",
                schema: "public",
                table: "org_profile",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "public",
                table: "org_profile",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "UpdatedBy",
                schema: "public",
                table: "org_profile",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddPrimaryKey(
                name: "PK_org_profile",
                schema: "public",
                table: "org_profile",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_org_profile_OwnerType_OwnerId",
                schema: "public",
                table: "org_profile",
                columns: new[] { "OwnerType", "OwnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_org_profile_TenantId_OrgId",
                schema: "public",
                table: "org_profile",
                columns: new[] { "TenantId", "OrgId" });

            migrationBuilder.CreateIndex(
                name: "IX_org_profile_TenantId_OrgId_TaxCode",
                schema: "public",
                table: "org_profile",
                columns: new[] { "TenantId", "OrgId", "TaxCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_org_profile",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropIndex(
                name: "IX_org_profile_OwnerType_OwnerId",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropIndex(
                name: "IX_org_profile_TenantId_OrgId",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropIndex(
                name: "IX_org_profile_TenantId_OrgId_TaxCode",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropColumn(
                name: "Id",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropColumn(
                name: "OrgId",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropColumn(
                name: "TaxCode",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "public",
                table: "org_profile");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                schema: "public",
                table: "org_profile");

            migrationBuilder.RenameColumn(
                name: "BusinessProfileId",
                table: "org_structure_unit",
                newName: "LegalEntityId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_org_profile",
                schema: "public",
                table: "org_profile",
                columns: new[] { "OwnerType", "OwnerId" });
        }
    }
}

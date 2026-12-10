using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sample.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class AddNumberingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "numbering");

            migrationBuilder.CreateTable(
                name: "numbering_templates",
                schema: "numbering",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrgId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Format = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ResetCycle = table.Column<int>(type: "integer", nullable: false),
                    Step = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    HistoryEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_numbering_templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "numbering_history",
                schema: "numbering",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrgId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodKey = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PartitionKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Counter = table.Column<long>(type: "bigint", nullable: false),
                    FormattedValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    GeneratedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ContextJson = table.Column<string>(type: "text", nullable: false, defaultValue: "{}"),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_numbering_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_numbering_history_numbering_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "numbering",
                        principalTable: "numbering_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "numbering_sequences",
                schema: "numbering",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrgId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodKey = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: ""),
                    PartitionKey = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false, defaultValue: ""),
                    Counter = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    State = table.Column<string>(type: "text", nullable: false, defaultValue: "{}"),
                    LastGeneratedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_numbering_sequences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_numbering_sequences_numbering_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "numbering",
                        principalTable: "numbering_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_History_TemplateActive",
                schema: "numbering",
                table: "numbering_history",
                columns: new[] { "TemplateId", "IsDeleted", "GeneratedAt" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_History_TenantId",
                schema: "numbering",
                table: "numbering_history",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Sequence_TenantId",
                schema: "numbering",
                table: "numbering_sequences",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UQ_Sequence_Identity",
                schema: "numbering",
                table: "numbering_sequences",
                columns: new[] { "TemplateId", "PeriodKey", "PartitionKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Template_TenantId",
                schema: "numbering",
                table: "numbering_templates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UQ_Template_TenantOrgKey",
                schema: "numbering",
                table: "numbering_templates",
                columns: new[] { "TenantId", "OrgId", "Key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "numbering_history",
                schema: "numbering");

            migrationBuilder.DropTable(
                name: "numbering_sequences",
                schema: "numbering");

            migrationBuilder.DropTable(
                name: "numbering_templates",
                schema: "numbering");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorCustomerRepresentativeAndContacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "contact_name",
                table: "partners",
                newName: "representative_name");

            migrationBuilder.CreateTable(
                name: "partner_contacts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    partner_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_partner_contacts", x => x.id);
                    table.CheckConstraint("ck_partner_contacts_name", "name ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_partner_contacts_partners_partner_id",
                        column: x => x.partner_id,
                        principalTable: "partners",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_contacts",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    partner_contact_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_contacts", x => new { x.project_id, x.partner_contact_id });
                    table.ForeignKey(
                        name: "fk_project_contacts_partner_contacts_partner_contact_id",
                        column: x => x.partner_contact_id,
                        principalTable: "partner_contacts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contacts_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_partner_contacts_partner_id",
                table: "partner_contacts",
                column: "partner_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contacts_partner_contact_id",
                table: "project_contacts",
                column: "partner_contact_id");

            // Preserve legacy project-level contact names by migrating them to partner_contacts + project_contacts.
            migrationBuilder.Sql("""
                INSERT INTO partner_contacts (partner_id, name, created_at)
                SELECT DISTINCT ON (p.customer_partner_id, LOWER(BTRIM(p.customer_representative_name)))
                    p.customer_partner_id,
                    BTRIM(p.customer_representative_name),
                    COALESCE(p.created_at, NOW())
                FROM projects p
                WHERE p.customer_partner_id IS NOT NULL
                  AND NULLIF(BTRIM(p.customer_representative_name), '') IS NOT NULL
                ORDER BY p.customer_partner_id, LOWER(BTRIM(p.customer_representative_name)), p.id;

                INSERT INTO project_contacts (project_id, partner_contact_id, created_at)
                SELECT
                    p.id,
                    pc.id,
                    COALESCE(p.created_at, NOW())
                FROM projects p
                INNER JOIN partner_contacts pc
                    ON pc.partner_id = p.customer_partner_id
                   AND LOWER(BTRIM(pc.name)) = LOWER(BTRIM(p.customer_representative_name))
                   AND pc.deleted_at IS NULL
                WHERE p.customer_partner_id IS NOT NULL
                  AND NULLIF(BTRIM(p.customer_representative_name), '') IS NOT NULL
                ON CONFLICT (project_id, partner_contact_id) DO NOTHING;
                """);

            migrationBuilder.DropColumn(
                name: "customer_representative_name",
                table: "projects");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "customer_representative_name",
                table: "projects",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE projects p
                SET customer_representative_name = sub.name
                FROM (
                    SELECT DISTINCT ON (jc.project_id)
                        jc.project_id,
                        pc.name
                    FROM project_contacts jc
                    INNER JOIN partner_contacts pc ON pc.id = jc.partner_contact_id
                    WHERE pc.deleted_at IS NULL
                    ORDER BY jc.project_id, jc.created_at, pc.id
                ) sub
                WHERE p.id = sub.project_id;
                """);

            migrationBuilder.DropTable(
                name: "project_contacts");

            migrationBuilder.DropTable(
                name: "partner_contacts");

            migrationBuilder.RenameColumn(
                name: "representative_name",
                table: "partners",
                newName: "contact_name");
        }
    }
}

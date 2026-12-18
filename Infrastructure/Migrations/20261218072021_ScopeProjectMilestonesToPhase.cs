using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations;

public partial class ScopeProjectMilestonesToPhase : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Prevent the old API from changing milestones between the copy and the drop.
        migrationBuilder.Sql("LOCK TABLE projects, project_milestones IN ACCESS EXCLUSIVE MODE;");

        migrationBuilder.CreateTable(
            name: "project_phase_milestones",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                phase_id = table.Column<long>(type: "bigint", nullable: false),
                type = table.Column<int>(type: "integer", nullable: false),
                planned_date = table.Column<DateOnly>(type: "date", nullable: true),
                actual_date = table.Column<DateOnly>(type: "date", nullable: true),
                status = table.Column<int>(type: "integer", nullable: false),
                creator_id = table.Column<long>(type: "bigint", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_project_phase_milestones", x => x.id);
                table.CheckConstraint("ck_project_phase_milestones_type", "type BETWEEN 1 AND 5");
                table.CheckConstraint("ck_project_phase_milestones_status", "status BETWEEN 1 AND 3");
                table.ForeignKey(
                    name: "fk_project_phase_milestones_project_phases_phase_id",
                    column: x => x.phase_id,
                    principalTable: "project_phases",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_project_phase_milestones_phase_id_type",
            table: "project_phase_milestones",
            columns: new[] { "phase_id", "type" },
            unique: true);

        migrationBuilder.Sql("""
            WITH single_phase AS (
                SELECT project_id, MIN(id) AS phase_id
                FROM project_phases
                WHERE NOT is_general_finance
                GROUP BY project_id
                HAVING COUNT(*) = 1
            )
            INSERT INTO project_phase_milestones (
                phase_id, type, planned_date, actual_date, status, creator_id, created_at, last_modifier_id, last_modified_at
            )
            SELECT single_phase.phase_id, types.type, old.planned_date, old.actual_date,
                COALESCE(old.status, CASE
                    WHEN old.actual_date IS NOT NULL THEN 3
                    WHEN project.current_milestone = types.type THEN 2
                    ELSE 1
                END),
                old.creator_id, old.created_at, old.last_modifier_id, old.last_modified_at
            FROM single_phase
            JOIN projects AS project ON project.id = single_phase.project_id
            CROSS JOIN (VALUES (1), (2), (3), (4), (5)) AS types(type)
            LEFT JOIN project_milestones AS old ON old.project_id = project.id AND old.type = types.type
            WHERE old.id IS NOT NULL OR project.current_milestone = types.type;
            """);

        migrationBuilder.DropTable(name: "project_milestones");
        migrationBuilder.DropCheckConstraint(name: "ck_projects_current_milestone", table: "projects");
        migrationBuilder.DropColumn(name: "current_milestone", table: "projects");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("The project-level milestone data was deleted and cannot be restored by this migration.");
    }
}

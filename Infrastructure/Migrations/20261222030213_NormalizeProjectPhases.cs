using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeProjectPhases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                -- Project writes lock the project before modifying its phases.
                LOCK TABLE projects IN EXCLUSIVE MODE;
                LOCK TABLE project_phases IN ACCESS EXCLUSIVE MODE;

                WITH converted AS (
                    UPDATE project_phases
                    SET is_general_finance = FALSE
                    WHERE is_general_finance
                    RETURNING id, project_id
                ),
                revised AS (
                    UPDATE projects
                    SET revision = revision + 1
                    WHERE id IN (SELECT project_id FROM converted)
                )
                INSERT INTO audit_logs (
                    action, entity_table, entity_id, field_name, old_value, new_value, change_set_id, created_at
                )
                SELECT 'Update', 'ProjectPhase', id::text, 'IsGeneralFinance', 'True', 'False',
                       (SELECT gen_random_uuid()), CURRENT_TIMESTAMP
                FROM converted;
                """);

            migrationBuilder.DropIndex(
                name: "ix_project_phases_project_id",
                table: "project_phases");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_regular_phase",
                table: "project_phases",
                sql: "NOT is_general_finance");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Roll back the constraint without reclassifying phases already in use.
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_regular_phase",
                table: "project_phases");

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_project_id",
                table: "project_phases",
                column: "project_id",
                unique: true,
                filter: "is_general_finance");
        }
    }
}

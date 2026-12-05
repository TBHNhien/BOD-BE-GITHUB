using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeProjectProgressHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_progress_histories_statuses",
                table: "project_progress_histories");

            migrationBuilder.DropColumn(
                name: "status",
                table: "project_progress_histories");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_progress_histories_schedule_status",
                table: "project_progress_histories",
                sql: "schedule_status ~ '[^[:space:]]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_progress_histories_schedule_status",
                table: "project_progress_histories");

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "project_progress_histories",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            // Historical lifecycle statuses were dropped. Restore the column using each project's current status.
            migrationBuilder.Sql("""
                UPDATE project_progress_histories AS history
                SET status = project.status
                FROM projects AS project
                WHERE project.id = history.project_id;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "project_progress_histories",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_progress_histories_statuses",
                table: "project_progress_histories",
                sql: "status ~ '[^[:space:]]' AND schedule_status ~ '[^[:space:]]'");
        }
    }
}

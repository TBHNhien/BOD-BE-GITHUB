using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StandardizeProjectBaseFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_contracts_status",
                table: "project_contracts");

            migrationBuilder.AlterColumn<decimal>(
                name: "budget_cost",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "actual_cost_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases",
                sql: "status IN ('PLANNED', 'IN_PROGRESS', 'PENDING_ACCEPTANCE', 'ACCEPTED', 'ON_HOLD', 'CANCELLED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_manual_required_costs",
                table: "project_finances",
                sql: "snapshot_source <> 'LEGACY_MANUAL' OR (budget_cost IS NOT NULL AND actual_cost_cumulative IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_contracts_status",
                table: "project_contracts",
                sql: "status IN ('DRAFT', 'SIGNED', 'EFFECTIVE', 'EXPIRED', 'LIQUIDATED', 'TERMINATED')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous schema cannot represent unknown costs. Keep partial snapshots intact.
            migrationBuilder.Sql("""
                DO $migration$
                BEGIN
                    IF EXISTS (
                        SELECT FROM project_finances WHERE budget_cost IS NULL OR actual_cost_cumulative IS NULL
                    ) THEN
                        RAISE EXCEPTION 'Cannot roll back while project finance snapshots contain unknown costs';
                    END IF;
                END
                $migration$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_manual_required_costs",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_contracts_status",
                table: "project_contracts");

            migrationBuilder.AlterColumn<decimal>(
                name: "budget_cost",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "actual_cost_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases",
                sql: "status ~ '[^[:space:]]'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_contracts_status",
                table: "project_contracts",
                sql: "status ~ '[^[:space:]]'");
        }
    }
}

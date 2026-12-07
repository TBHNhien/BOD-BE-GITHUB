using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyPhaseReceiptFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_accepted_date",
                table: "project_phases");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases");

            migrationBuilder.AddColumn<bool>(
                name: "uses_receipt_finance",
                table: "project_phases",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "receipt_date",
                table: "project_phase_finances",
                type: "date",
                nullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "report_date",
                table: "project_cost_breakdowns",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases",
                sql: "status IN ('PLANNED', 'IN_PROGRESS', 'PENDING_ACCEPTANCE', 'ACCEPTED', 'ON_HOLD', 'CANCELLED', 'NOT_ACCEPTED', 'UAT', 'PARTIALLY_ACCEPTED')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse a destructive downgrade once the new business model has data.
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM project_phases WHERE uses_receipt_finance
                      OR status IN ('NOT_ACCEPTED','UAT','PARTIALLY_ACCEPTED')
                      OR accepted_date < COALESCE(actual_end_date, actual_start_date))
                    OR EXISTS (SELECT 1 FROM project_phase_finances WHERE update_origin = 'PHASE_RECEIPT' OR receipt_date IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM project_cost_breakdowns WHERE report_date IS NULL)
                  THEN RAISE EXCEPTION 'Cannot downgrade receipt finance with new data; keep this migration and use a forward fix.';
                  END IF;
                END $$;
                """);
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "uses_receipt_finance",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "receipt_date",
                table: "project_phase_finances");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "report_date",
                table: "project_cost_breakdowns",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_accepted_date",
                table: "project_phases",
                sql: "accepted_date >= COALESCE(actual_end_date, actual_start_date)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_status",
                table: "project_phases",
                sql: "status IN ('PLANNED', 'IN_PROGRESS', 'PENDING_ACCEPTANCE', 'ACCEPTED', 'ON_HOLD', 'CANCELLED')");
        }
    }
}

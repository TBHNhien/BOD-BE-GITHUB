using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ExpandProjectBase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "customer_partner_id",
                table: "projects",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "accepted_amount_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "paid_cost_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "received_amount_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "recognized_revenue_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            // A column default classifies existing snapshots without updating append-only rows.
            migrationBuilder.AddColumn<string>(
                name: "snapshot_source",
                table: "project_finances",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "LEGACY_MANUAL");

            migrationBuilder.CreateTable(
                name: "project_contracts",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    contract_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    contract_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    tax_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "VND"),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: true),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    payment_terms = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_contracts", x => x.project_id);
                    table.CheckConstraint("ck_project_contracts_contract_value", "contract_value >= 0 AND contract_value <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_contracts_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_project_contracts_effective_expiry", "effective_date <= expiry_date");
                    table.CheckConstraint("ck_project_contracts_number_name", "contract_number ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_project_contracts_status", "status ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_project_contracts_tax_amount", "tax_amount >= 0 AND tax_amount <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_project_contracts_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_phases",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    progress_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    planned_start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    actual_start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    actual_end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    accepted_date = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_phases", x => x.id);
                    table.CheckConstraint("ck_project_phases_accepted_date", "accepted_date >= COALESCE(actual_end_date, actual_start_date)");
                    table.CheckConstraint("ck_project_phases_actual_dates", "actual_start_date <= actual_end_date");
                    table.CheckConstraint("ck_project_phases_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_project_phases_planned_dates", "planned_start_date <= planned_end_date");
                    table.CheckConstraint("ck_project_phases_progress_percent", "progress_percent BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_project_phases_sequence", "sequence > 0");
                    table.CheckConstraint("ck_project_phases_status", "status ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_project_phases_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_phase_finances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    phase_id = table.Column<long>(type: "bigint", nullable: false),
                    allocated_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    budget_cost = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    actual_cost_cumulative = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    estimated_remaining_cost = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    accepted_amount_cumulative = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    recognized_revenue_cumulative = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    received_amount_cumulative = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    paid_cost_cumulative = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    expected_payment_date = table.Column<DateOnly>(type: "date", nullable: true),
                    expected_payment_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_phase_finances", x => x.id);
                    table.CheckConstraint("ck_project_phase_finances_accepted_amount_cumulative", "accepted_amount_cumulative >= 0 AND accepted_amount_cumulative <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_actual_cost_cumulative", "actual_cost_cumulative >= 0 AND actual_cost_cumulative <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_allocated_value", "allocated_value >= 0 AND allocated_value <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_budget_cost", "budget_cost >= 0 AND budget_cost <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_estimated_remaining_cost", "estimated_remaining_cost >= 0 AND estimated_remaining_cost <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_expected_payment_amount", "expected_payment_amount >= 0 AND expected_payment_amount <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_paid_cost_cumulative", "paid_cost_cumulative >= 0 AND paid_cost_cumulative <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_received_amount_cumulative", "received_amount_cumulative >= 0 AND received_amount_cumulative <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_phase_finances_recognized_revenue_cumulative", "recognized_revenue_cumulative >= 0 AND recognized_revenue_cumulative <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_project_phase_finances_application_user_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_project_phase_finances_project_phases_phase_id",
                        column: x => x.phase_id,
                        principalTable: "project_phases",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_projects_customer_partner_id",
                table: "projects",
                column: "customer_partner_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_accepted_amount_cumulative",
                table: "project_finances",
                sql: "accepted_amount_cumulative >= 0 AND accepted_amount_cumulative <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_paid_cost_cumulative",
                table: "project_finances",
                sql: "paid_cost_cumulative >= 0 AND paid_cost_cumulative <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_received_amount_cumulative",
                table: "project_finances",
                sql: "received_amount_cumulative >= 0 AND received_amount_cumulative <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_recognized_revenue_cumulative",
                table: "project_finances",
                sql: "recognized_revenue_cumulative >= 0 AND recognized_revenue_cumulative <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_snapshot_source",
                table: "project_finances",
                sql: "snapshot_source IN ('LEGACY_MANUAL', 'PHASE_ROLLUP')");

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_created_by_user_id",
                table: "project_phase_finances",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_phase_id_recorded_at_id",
                table: "project_phase_finances",
                columns: new[] { "phase_id", "recorded_at", "id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_project_id_code",
                table: "project_phases",
                columns: new[] { "project_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_project_id_sequence",
                table: "project_phases",
                columns: new[] { "project_id", "sequence" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_projects_partners_customer_partner_id",
                table: "projects",
                column: "customer_partner_id",
                principalTable: "partners",
                principalColumn: "id");

            migrationBuilder.Sql("""
                CREATE FUNCTION prevent_project_phase_finance_snapshot_changes() RETURNS trigger
                LANGUAGE plpgsql AS $function$
                BEGIN
                    RAISE EXCEPTION 'Project phase finance snapshots are append-only' USING ERRCODE = '55000';
                END;
                $function$;

                CREATE TRIGGER project_phase_finances_append_only
                BEFORE UPDATE OR DELETE ON project_phase_finances
                FOR EACH ROW EXECUTE FUNCTION prevent_project_phase_finance_snapshot_changes();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER project_phase_finances_append_only ON project_phase_finances;
                DROP FUNCTION prevent_project_phase_finance_snapshot_changes();
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_projects_partners_customer_partner_id",
                table: "projects");

            migrationBuilder.DropTable(
                name: "project_contracts");

            migrationBuilder.DropTable(
                name: "project_phase_finances");

            migrationBuilder.DropTable(
                name: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_projects_customer_partner_id",
                table: "projects");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_accepted_amount_cumulative",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_paid_cost_cumulative",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_received_amount_cumulative",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_recognized_revenue_cumulative",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_snapshot_source",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "customer_partner_id",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "accepted_amount_cumulative",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "paid_cost_cumulative",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "received_amount_cumulative",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "recognized_revenue_cumulative",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "snapshot_source",
                table: "project_finances");
        }
    }
}

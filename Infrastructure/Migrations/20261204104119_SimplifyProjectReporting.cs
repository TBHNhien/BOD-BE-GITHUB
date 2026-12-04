using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyProjectReporting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE project_phases DROP CONSTRAINT IF EXISTS fk_phase_final_acceptance_line;
                ALTER TABLE project_sows DROP CONSTRAINT IF EXISTS fk_sow_current_version_owner;
                DROP FUNCTION IF EXISTS project_contract_current_tax(bigint);
                DROP FUNCTION IF EXISTS project_contract_current_value(bigint);
                DROP FUNCTION IF EXISTS project_contract_effective_addenda(bigint,date);
                TRUNCATE TABLE project_finances, project_phase_finances, project_progress_histories;
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_project_contracts_asp_net_users_confirmed_by_user_id",
                table: "project_contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_project_finances_project_acceptances_project_id_source_acce",
                table: "project_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_finances_project_contract_addenda_project_id_source",
                table: "project_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_project_acceptances_project_id_sourc",
                table: "project_phase_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_project_contract_addenda_project_id_",
                table: "project_phase_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phases_project_acceptances_project_id_final_accepta",
                table: "project_phases");

            migrationBuilder.DropForeignKey(
                name: "fk_project_sow_versions_project_contract_addenda_project_id_ba",
                table: "project_sow_versions");

            migrationBuilder.DropForeignKey(
                name: "fk_project_sows_project_sow_versions_project_id_current_versio",
                table: "project_sows");

            migrationBuilder.DropTable(
                name: "project_acceptance_addenda");

            migrationBuilder.DropTable(
                name: "project_acceptance_files");

            migrationBuilder.DropTable(
                name: "project_acceptance_phase_sows");

            migrationBuilder.DropTable(
                name: "project_addendum_files");

            migrationBuilder.DropTable(
                name: "project_contract_addendum_phases");

            migrationBuilder.DropTable(
                name: "project_contract_files");

            migrationBuilder.DropTable(
                name: "project_sow_version_files");

            migrationBuilder.DropTable(
                name: "project_acceptance_phases");

            migrationBuilder.DropTable(
                name: "project_sow_version_phases");

            migrationBuilder.DropTable(
                name: "project_acceptances");

            migrationBuilder.DropTable(
                name: "project_contract_addenda");

            migrationBuilder.DropTable(
                name: "project_sow_versions");

            migrationBuilder.DropTable(
                name: "project_sows");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_progress_histories_summary",
                table: "project_progress_histories");

            migrationBuilder.DropIndex(
                name: "ix_project_phases_project_id_final_acceptance_id",
                table: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_project_id_source_acceptance_id",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_project_id_source_addendum_id",
                table: "project_phase_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phase_finances_accepted_amount_cumulative",
                table: "project_phase_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phase_finances_allocated_value",
                table: "project_phase_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phase_finances_expected_payment_amount",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_finances_project_id_source_acceptance_id",
                table: "project_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_finances_project_id_source_addendum_id",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_accepted_amount_cumulative",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_manual_required_costs",
                table: "project_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_contracts_confirmed_by_user_id",
                table: "project_contracts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_contracts_number_name",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "final_acceptance_id",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "accepted_amount_cumulative",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "allocated_value",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "expected_payment_amount",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "expected_payment_condition",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "expected_payment_date",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "source_acceptance_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "source_addendum_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "accepted_amount_cumulative",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "source_acceptance_id",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "source_addendum_id",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "confirmed_at",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "confirmed_by_user_id",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "customer_signer_name",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "customer_signer_title",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "last_correction_reason",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "missing_signed_copy_reason",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "our_signer_name",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "our_signer_title",
                table: "project_contracts");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "start_date",
                table: "projects",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<decimal>(
                name: "progress_percent",
                table: "projects",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<int>(
                name: "headcount",
                table: "projects",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<decimal>(
                name: "estimated_man_months",
                table: "projects",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2);

            migrationBuilder.AddColumn<DateOnly>(
                name: "actual_start_date",
                table: "projects",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "projects",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "VND");

            migrationBuilder.AddColumn<bool>(
                name: "receipts_include_vat",
                table: "projects",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "resource_ba",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "resource_dev",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "resource_implementation",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "resource_pmo",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "resource_qa",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "resource_support_ops",
                table: "projects",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "progress_percent",
                table: "project_progress_histories",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AddColumn<decimal>(
                name: "planned_progress_percent",
                table: "project_progress_histories",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "report_date",
                table: "project_progress_histories",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AlterColumn<decimal>(
                name: "progress_percent",
                table: "project_phases",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_value",
                table: "project_phases",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "expected_acceptance_date",
                table: "project_phases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "expected_payment_amount",
                table: "project_phases",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "expected_payment_condition",
                table: "project_phases",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "expected_payment_date",
                table: "project_phases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_general_finance",
                table: "project_phases",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "planned_progress_percent",
                table: "project_phases",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "tax_amount",
                table: "project_phases",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "changed_fields",
                table: "project_phase_finances",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<DateOnly>(
                name: "report_date",
                table: "project_phase_finances",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AlterColumn<string>(
                name: "snapshot_source",
                table: "project_finances",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "PHASE_ROLLUP",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldDefaultValue: "LEGACY_MANUAL");

            migrationBuilder.AlterColumn<decimal>(
                name: "contract_revenue",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2);

            migrationBuilder.AddColumn<DateOnly>(
                name: "report_date",
                table: "project_finances",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "source_dates_json",
                table: "project_finances",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<decimal>(
                name: "contract_value",
                table: "project_contracts",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2);

            migrationBuilder.CreateTable(
                name: "project_ar_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    report_date = table.Column<DateOnly>(type: "date", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    project_revision = table.Column<long>(type: "bigint", nullable: false),
                    change_set_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_ar_reports", x => x.id);
                    table.CheckConstraint("ck_project_ar_amount", "amount >= 0 AND amount <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_project_ar_reports_asp_net_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_ar_reports_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_contract_value_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    changed_fields = table.Column<string[]>(type: "text[]", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    report_date = table.Column<DateOnly>(type: "date", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    contract_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    tax_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    project_revision = table.Column<long>(type: "bigint", nullable: false),
                    change_set_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_contract_value_reports", x => x.id);
                    table.CheckConstraint("ck_contract_value_reports_amounts", "contract_value >= 0 AND tax_amount >= 0 AND contract_value <> 'NaN'::numeric AND tax_amount <> 'NaN'::numeric AND cardinality(changed_fields) > 0 AND changed_fields <@ ARRAY['ContractValue','TaxAmount']::text[]");
                    table.ForeignKey(
                        name: "fk_project_contract_value_reports_asp_net_users_created_by_user_",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_value_reports_project_contracts_project_id",
                        column: x => x.project_id,
                        principalTable: "project_contracts",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_cost_breakdowns",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    report_date = table.Column<DateOnly>(type: "date", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    personnel = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    infra_cloud = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    equipment_iot = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    outsource = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    operations = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    other = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    project_revision = table.Column<long>(type: "bigint", nullable: false),
                    change_set_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_cost_breakdowns", x => x.id);
                    table.CheckConstraint("ck_project_breakdown_amounts", "personnel >= 0 AND infra_cloud >= 0 AND equipment_iot >= 0 AND outsource >= 0 AND operations >= 0 AND other >= 0 AND personnel <> 'NaN'::numeric AND infra_cloud <> 'NaN'::numeric AND equipment_iot <> 'NaN'::numeric AND outsource <> 'NaN'::numeric AND operations <> 'NaN'::numeric AND other <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_project_cost_breakdowns_asp_net_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_cost_breakdowns_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_document_upload_batches",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payload_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    file_ids = table.Column<long[]>(type: "bigint[]", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_document_upload_batches", x => x.id);
                    table.ForeignKey(
                        name: "fk_project_document_upload_batches_asp_net_users_created_by_user",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_document_upload_batches_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_documents",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    phase_id = table.Column<long>(type: "bigint", nullable: true),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    display_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    document_status = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    document_date = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_documents", x => x.id);
                    table.CheckConstraint("ck_project_document_phase", "phase_id IS NULL OR type = 'ACCEPTANCE'");
                    table.CheckConstraint("ck_project_document_type", "type IN ('CONTRACT','ADDENDUM','SOW','ACCEPTANCE')");
                    table.ForeignKey(
                        name: "fk_project_documents_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_documents_project_phases_project_id_phase_id",
                        columns: x => new { x.project_id, x.phase_id },
                        principalTable: "project_phases",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_documents_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_phase_progress_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    changed_fields = table.Column<string[]>(type: "text[]", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    phase_id = table.Column<long>(type: "bigint", nullable: false),
                    report_date = table.Column<DateOnly>(type: "date", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    progress_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    planned_progress_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_phase_progress_reports", x => x.id);
                    table.CheckConstraint("ck_phase_progress_range", "progress_percent BETWEEN 0 AND 100 AND planned_progress_percent BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "fk_project_phase_progress_reports_asp_net_users_created_by_user_",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_phase_progress_reports_project_phases_project_id_ph",
                        columns: x => new { x.project_id, x.phase_id },
                        principalTable: "project_phases",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_sales_accounts",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_sales_accounts", x => new { x.project_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_project_sales_accounts_application_user_user_id",
                        column: x => x.user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sales_accounts_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_currency",
                table: "projects",
                sql: "currency ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_resources",
                table: "projects",
                sql: "resource_dev >= 0 AND resource_ba >= 0 AND resource_qa >= 0 AND resource_implementation >= 0 AND resource_support_ops >= 0 AND resource_pmo >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_project_progress_histories_project_id_report_date_recorded_",
                table: "project_progress_histories",
                columns: new[] { "project_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_progress_planned_percent",
                table: "project_progress_histories",
                sql: "planned_progress_percent BETWEEN 0 AND 100");

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_project_id",
                table: "project_phases",
                column: "project_id",
                unique: true,
                filter: "is_general_finance");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phases_values",
                table: "project_phases",
                sql: "(allocated_value IS NULL OR (allocated_value >= 0 AND allocated_value <> 'NaN'::numeric)) AND (tax_amount IS NULL OR (tax_amount >= 0 AND tax_amount <> 'NaN'::numeric)) AND (expected_payment_amount IS NULL OR (expected_payment_amount >= 0 AND expected_payment_amount <> 'NaN'::numeric)) AND (planned_progress_percent IS NULL OR planned_progress_percent BETWEEN 0 AND 100)");

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_phase_id_report_date_recorded_at_id",
                table: "project_phase_finances",
                columns: new[] { "phase_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.AddCheckConstraint(
                name: "ck_phase_finance_fields",
                table: "project_phase_finances",
                sql: "cardinality(changed_fields) > 0 AND changed_fields <@ ARRAY['BudgetCost','ActualCostCumulative','EstimatedRemainingCost','RecognizedRevenueCumulative','ReceivedAmountCumulative','PaidCostCumulative']::text[]");

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_project_id_report_date_recorded_at_id",
                table: "project_finances",
                columns: new[] { "project_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_contracts_number_name",
                table: "project_contracts",
                sql: "(contract_number IS NULL OR contract_number = '' OR contract_number ~ '[^[:space:]]') AND (name IS NULL OR name = '' OR name ~ '[^[:space:]]')");

            migrationBuilder.CreateIndex(
                name: "ix_project_ar_reports_created_by_user_id",
                table: "project_ar_reports",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_ar_reports_project_id_report_date_recorded_at_id",
                table: "project_ar_reports",
                columns: new[] { "project_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_value_reports_created_by_user_id",
                table: "project_contract_value_reports",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_value_reports_project_id_report_date_recor",
                table: "project_contract_value_reports",
                columns: new[] { "project_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_cost_breakdowns_created_by_user_id",
                table: "project_cost_breakdowns",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_cost_breakdowns_project_id_report_date_recorded_at_",
                table: "project_cost_breakdowns",
                columns: new[] { "project_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_document_upload_batches_created_by_user_id",
                table: "project_document_upload_batches",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_document_upload_batches_project_id_operation_id",
                table: "project_document_upload_batches",
                columns: new[] { "project_id", "operation_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_documents_file_attachment_id",
                table: "project_documents",
                column: "file_attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_documents_project_id_file_attachment_id",
                table: "project_documents",
                columns: new[] { "project_id", "file_attachment_id" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_project_documents_project_id_phase_id",
                table: "project_documents",
                columns: new[] { "project_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_documents_project_id_type",
                table: "project_documents",
                columns: new[] { "project_id", "type" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_progress_reports_created_by_user_id",
                table: "project_phase_progress_reports",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_progress_reports_project_id_phase_id",
                table: "project_phase_progress_reports",
                columns: new[] { "project_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_progress_reports_project_id_report_date_recor",
                table: "project_phase_progress_reports",
                columns: new[] { "project_id", "report_date", "recorded_at", "id" },
                descending: new[] { false, true, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_sales_accounts_user_id",
                table: "project_sales_accounts",
                column: "user_id");

            migrationBuilder.Sql("""
                DELETE FROM project_contracts;
                UPDATE projects SET progress_percent = NULL, headcount = NULL;
                UPDATE project_phases SET progress_percent = NULL;
                ALTER TABLE project_documents ADD CONSTRAINT fk_project_documents_private_owner
                    FOREIGN KEY (project_id,file_attachment_id) REFERENCES file_attachments(owner_project_id,id);
                CREATE FUNCTION prevent_project_reporting_changes() RETURNS trigger LANGUAGE plpgsql AS $body$
                BEGIN RAISE EXCEPTION 'Project report history is append-only'; END;
                $body$;
                CREATE TRIGGER project_contract_value_reports_append_only BEFORE UPDATE OR DELETE ON project_contract_value_reports
                    FOR EACH ROW EXECUTE FUNCTION prevent_project_reporting_changes();
                CREATE TRIGGER project_phase_progress_reports_append_only BEFORE UPDATE OR DELETE ON project_phase_progress_reports
                    FOR EACH ROW EXECUTE FUNCTION prevent_project_reporting_changes();
                CREATE TRIGGER project_cost_breakdowns_append_only BEFORE UPDATE OR DELETE ON project_cost_breakdowns
                    FOR EACH ROW EXECUTE FUNCTION prevent_project_reporting_changes();
                CREATE TRIGGER project_ar_reports_append_only BEFORE UPDATE OR DELETE ON project_ar_reports
                    FOR EACH ROW EXECUTE FUNCTION prevent_project_reporting_changes();
                CREATE TRIGGER project_progress_histories_append_only BEFORE UPDATE OR DELETE ON project_progress_histories
                    FOR EACH ROW EXECUTE FUNCTION prevent_project_reporting_changes();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $body$ BEGIN
                    IF EXISTS (SELECT 1 FROM project_contract_value_reports) OR EXISTS (SELECT 1 FROM project_phase_finances)
                       OR EXISTS (SELECT 1 FROM project_finances) OR EXISTS (SELECT 1 FROM project_phase_progress_reports)
                       OR EXISTS (SELECT 1 FROM project_cost_breakdowns) OR EXISTS (SELECT 1 FROM project_ar_reports)
                       OR EXISTS (SELECT 1 FROM project_documents) OR EXISTS (SELECT 1 FROM project_document_upload_batches)
                       OR EXISTS (SELECT 1 FROM projects WHERE progress_percent IS NULL OR headcount IS NULL OR estimated_man_months IS NULL OR start_date IS NULL)
                       OR EXISTS (SELECT 1 FROM project_phases WHERE progress_percent IS NULL)
                    THEN RAISE EXCEPTION 'Cannot downgrade Project v2 data to the legacy workflow. Use a reviewed forward migration.';
                    END IF;
                END $body$;
                DROP TRIGGER IF EXISTS project_progress_histories_append_only ON project_progress_histories;
                ALTER TABLE project_documents DROP CONSTRAINT IF EXISTS fk_project_documents_private_owner;
                """);

            migrationBuilder.DropTable(
                name: "project_ar_reports");

            migrationBuilder.DropTable(
                name: "project_contract_value_reports");

            migrationBuilder.DropTable(
                name: "project_cost_breakdowns");

            migrationBuilder.DropTable(
                name: "project_document_upload_batches");

            migrationBuilder.DropTable(
                name: "project_documents");

            migrationBuilder.DropTable(
                name: "project_phase_progress_reports");

            migrationBuilder.DropTable(
                name: "project_sales_accounts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_currency",
                table: "projects");

            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_resources",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_project_progress_histories_project_id_report_date_recorded_",
                table: "project_progress_histories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_progress_planned_percent",
                table: "project_progress_histories");

            migrationBuilder.DropIndex(
                name: "ix_project_phases_project_id",
                table: "project_phases");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_phases_values",
                table: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_phase_id_report_date_recorded_at_id",
                table: "project_phase_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_phase_finance_fields",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_finances_project_id_report_date_recorded_at_id",
                table: "project_finances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_project_contracts_number_name",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "actual_start_date",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "receipts_include_vat",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_ba",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_dev",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_implementation",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_pmo",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_qa",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_support_ops",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "planned_progress_percent",
                table: "project_progress_histories");

            migrationBuilder.DropColumn(
                name: "report_date",
                table: "project_progress_histories");

            migrationBuilder.DropColumn(
                name: "allocated_value",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "expected_acceptance_date",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "expected_payment_amount",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "expected_payment_condition",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "expected_payment_date",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "is_general_finance",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "planned_progress_percent",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "tax_amount",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "changed_fields",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "report_date",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "report_date",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "source_dates_json",
                table: "project_finances");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "start_date",
                table: "projects",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "progress_percent",
                table: "projects",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "headcount",
                table: "projects",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "estimated_man_months",
                table: "projects",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "progress_percent",
                table: "project_progress_histories",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "progress_percent",
                table: "project_phases",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "final_acceptance_id",
                table: "project_phases",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "accepted_amount_cumulative",
                table: "project_phase_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_value",
                table: "project_phase_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "expected_payment_amount",
                table: "project_phase_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "expected_payment_condition",
                table: "project_phase_finances",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "expected_payment_date",
                table: "project_phase_finances",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "source_acceptance_id",
                table: "project_phase_finances",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "source_addendum_id",
                table: "project_phase_finances",
                type: "bigint",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "snapshot_source",
                table: "project_finances",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "LEGACY_MANUAL",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldDefaultValue: "PHASE_ROLLUP");

            migrationBuilder.AlterColumn<decimal>(
                name: "contract_revenue",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "accepted_amount_cumulative",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "source_acceptance_id",
                table: "project_finances",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "source_addendum_id",
                table: "project_finances",
                type: "bigint",
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "contract_value",
                table: "project_contracts",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "confirmed_at",
                table: "project_contracts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "confirmed_by_user_id",
                table: "project_contracts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_signer_name",
                table: "project_contracts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_signer_title",
                table: "project_contracts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "last_correction_reason",
                table: "project_contracts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "missing_signed_copy_reason",
                table: "project_contracts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_signer_name",
                table: "project_contracts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_signer_title",
                table: "project_contracts",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "project_acceptances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    acceptance_date = table.Column<DateOnly>(type: "date", nullable: true),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    customer_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    missing_signed_copy_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    normalized_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    open_issues = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    our_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    our_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    replaces_acceptance_id = table.Column<long>(type: "bigint", nullable: true),
                    reported_cumulative_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    result_summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    void_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_acceptances", x => x.id);
                    table.UniqueConstraint("ak_project_acceptances_project_id_id", x => new { x.project_id, x.id });
                    table.CheckConstraint("ck_acceptances_replacement", "replaces_acceptance_id IS NULL OR replaces_acceptance_id <> id");
                    table.CheckConstraint("ck_acceptances_reported_amount", "reported_cumulative_amount IS NULL OR (reported_cumulative_amount >= 0 AND reported_cumulative_amount <> 'NaN'::numeric)");
                    table.CheckConstraint("ck_acceptances_signed", "status <> 'SIGNED' OR (number IS NOT NULL AND btrim(number) <> '' AND signed_date IS NOT NULL AND acceptance_date IS NOT NULL AND confirmed_at IS NOT NULL AND confirmed_by_user_id IS NOT NULL)");
                    table.CheckConstraint("ck_acceptances_status", "status IN ('DRAFT','PENDING_SIGNATURE','SIGNED','CANCELLED','VOIDED')");
                    table.ForeignKey(
                        name: "fk_project_acceptances_asp_net_users_confirmed_by_user_id",
                        column: x => x.confirmed_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptances_asp_net_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptances_asp_net_users_voided_by_user_id",
                        column: x => x.voided_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptances_project_acceptances_project_id_replaces",
                        columns: x => new { x.project_id, x.replaces_acceptance_id },
                        principalTable: "project_acceptances",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptances_project_contracts_project_id",
                        column: x => x.project_id,
                        principalTable: "project_contracts",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_contract_addenda",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    affected_scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    affects_other = table.Column<bool>(type: "boolean", nullable: false),
                    affects_payment_terms = table.Column<bool>(type: "boolean", nullable: false),
                    affects_schedule = table.Column<bool>(type: "boolean", nullable: false),
                    affects_scope = table.Column<bool>(type: "boolean", nullable: false),
                    affects_tax = table.Column<bool>(type: "boolean", nullable: false),
                    affects_value = table.Column<bool>(type: "boolean", nullable: false),
                    application_order = table.Column<int>(type: "integer", nullable: false),
                    change_summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    customer_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    missing_signed_copy_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    new_expiry_date = table.Column<DateOnly>(type: "date", nullable: true),
                    new_payment_terms = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    normalized_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    our_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    our_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    replaces_addendum_id = table.Column<long>(type: "bigint", nullable: true),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    tax_delta = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    value_delta = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    void_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_contract_addenda", x => x.id);
                    table.UniqueConstraint("ak_project_contract_addenda_project_id_id", x => new { x.project_id, x.id });
                    table.CheckConstraint("ck_addenda_amounts", "value_delta <> 'NaN'::numeric AND (tax_delta IS NULL OR tax_delta <> 'NaN'::numeric) AND (affects_value OR value_delta = 0)");
                    table.CheckConstraint("ck_addenda_replacement", "replaces_addendum_id IS NULL OR replaces_addendum_id <> id");
                    table.CheckConstraint("ck_addenda_scope", "affected_scope IN ('WHOLE_PROJECT','SELECTED_PHASES')");
                    table.CheckConstraint("ck_addenda_signed", "status <> 'SIGNED' OR (number IS NOT NULL AND btrim(number) <> '' AND signed_date IS NOT NULL AND effective_date IS NOT NULL AND confirmed_by_user_id IS NOT NULL AND confirmed_at IS NOT NULL)");
                    table.CheckConstraint("ck_addenda_status", "status IN ('DRAFT','PENDING_SIGNATURE','SIGNED','CANCELLED','VOIDED')");
                    table.ForeignKey(
                        name: "fk_project_contract_addenda_asp_net_users_confirmed_by_user_id",
                        column: x => x.confirmed_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_addenda_asp_net_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_addenda_asp_net_users_voided_by_user_id",
                        column: x => x.voided_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_addenda_project_contract_addenda_project_i",
                        columns: x => new { x.project_id, x.replaces_addendum_id },
                        principalTable: "project_contract_addenda",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_addenda_project_contracts_project_id",
                        column: x => x.project_id,
                        principalTable: "project_contracts",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_contract_files",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_contract_files", x => new { x.project_id, x.file_attachment_id });
                    table.ForeignKey(
                        name: "fk_project_contract_files_asp_net_users_attached_by_user_id",
                        column: x => x.attached_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_files_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_files_project_contracts_project_id",
                        column: x => x.project_id,
                        principalTable: "project_contracts",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_acceptance_files",
                columns: table => new
                {
                    acceptance_id = table.Column<long>(type: "bigint", nullable: false),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_acceptance_files", x => new { x.acceptance_id, x.file_attachment_id });
                    table.ForeignKey(
                        name: "fk_project_acceptance_files_asp_net_users_attached_by_user_id",
                        column: x => x.attached_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptance_files_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptance_files_project_acceptances_project_id_acc",
                        columns: x => new { x.project_id, x.acceptance_id },
                        principalTable: "project_acceptances",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_acceptance_phases",
                columns: table => new
                {
                    acceptance_id = table.Column<long>(type: "bigint", nullable: false),
                    phase_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    accepted_content = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    accepted_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    completes_phase_scope = table.Column<bool>(type: "boolean", nullable: false),
                    issue_due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    remaining_issues = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    value_kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_acceptance_phases", x => new { x.acceptance_id, x.phase_id });
                    table.UniqueConstraint("ak_project_acceptance_phases_project_id_acceptance_id_phase_id", x => new { x.project_id, x.acceptance_id, x.phase_id });
                    table.CheckConstraint("ck_acceptance_phases_value", "(value_kind = 'TECHNICAL_ONLY' AND accepted_value IS NULL) OR (value_kind = 'MONETARY' AND accepted_value IS NOT NULL AND accepted_value >= 0 AND accepted_value <> 'NaN'::numeric)");
                    table.ForeignKey(
                        name: "fk_project_acceptance_phases_project_acceptances_project_id_ac",
                        columns: x => new { x.project_id, x.acceptance_id },
                        principalTable: "project_acceptances",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptance_phases_project_phases_project_id_phase_id",
                        columns: x => new { x.project_id, x.phase_id },
                        principalTable: "project_phases",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_acceptance_addenda",
                columns: table => new
                {
                    acceptance_id = table.Column<long>(type: "bigint", nullable: false),
                    addendum_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_acceptance_addenda", x => new { x.acceptance_id, x.addendum_id });
                    table.ForeignKey(
                        name: "fk_project_acceptance_addenda_project_acceptances_project_id_a",
                        columns: x => new { x.project_id, x.acceptance_id },
                        principalTable: "project_acceptances",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_acceptance_addenda_project_contract_addenda_project",
                        columns: x => new { x.project_id, x.addendum_id },
                        principalTable: "project_contract_addenda",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_addendum_files",
                columns: table => new
                {
                    addendum_id = table.Column<long>(type: "bigint", nullable: false),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_addendum_files", x => new { x.addendum_id, x.file_attachment_id });
                    table.ForeignKey(
                        name: "fk_project_addendum_files_asp_net_users_attached_by_user_id",
                        column: x => x.attached_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_addendum_files_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_addendum_files_project_contract_addenda_project_id_",
                        columns: x => new { x.project_id, x.addendum_id },
                        principalTable: "project_contract_addenda",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_contract_addendum_phases",
                columns: table => new
                {
                    addendum_id = table.Column<long>(type: "bigint", nullable: false),
                    phase_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_contract_addendum_phases", x => new { x.addendum_id, x.phase_id });
                    table.ForeignKey(
                        name: "fk_project_contract_addendum_phases_project_contract_addenda_p",
                        columns: x => new { x.project_id, x.addendum_id },
                        principalTable: "project_contract_addenda",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_contract_addendum_phases_project_phases_project_id_",
                        columns: x => new { x.project_id, x.phase_id },
                        principalTable: "project_phases",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_acceptance_phase_sows",
                columns: table => new
                {
                    acceptance_id = table.Column<long>(type: "bigint", nullable: false),
                    phase_id = table.Column<long>(type: "bigint", nullable: false),
                    sow_version_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_acceptance_phase_sows", x => new { x.acceptance_id, x.phase_id, x.sow_version_id });
                    table.ForeignKey(
                        name: "fk_project_acceptance_phase_sows_project_acceptance_phases_pro",
                        columns: x => new { x.project_id, x.acceptance_id, x.phase_id },
                        principalTable: "project_acceptance_phases",
                        principalColumns: new[] { "project_id", "acceptance_id", "phase_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_sow_version_files",
                columns: table => new
                {
                    sow_version_id = table.Column<long>(type: "bigint", nullable: false),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_sow_version_files", x => new { x.sow_version_id, x.file_attachment_id });
                    table.ForeignKey(
                        name: "fk_project_sow_version_files_asp_net_users_attached_by_user_id",
                        column: x => x.attached_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sow_version_files_file_attachments_file_attachment_",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_sow_version_phases",
                columns: table => new
                {
                    sow_version_id = table.Column<long>(type: "bigint", nullable: false),
                    phase_id = table.Column<long>(type: "bigint", nullable: false),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_sow_version_phases", x => new { x.sow_version_id, x.phase_id });
                    table.UniqueConstraint("ak_project_sow_version_phases_project_id_sow_version_id_phase_", x => new { x.project_id, x.sow_version_id, x.phase_id });
                    table.ForeignKey(
                        name: "fk_project_sow_version_phases_project_phases_project_id_phase_",
                        columns: x => new { x.project_id, x.phase_id },
                        principalTable: "project_phases",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_sow_versions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    sow_id = table.Column<long>(type: "bigint", nullable: false),
                    acceptance_criteria_text = table.Column<string>(type: "text", nullable: false),
                    basis_addendum_id = table.Column<long>(type: "bigint", nullable: true),
                    confirmation_date = table.Column<DateOnly>(type: "date", nullable: true),
                    confirmation_description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    confirmation_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    customer_responsibilities_text = table.Column<string>(type: "text", nullable: true),
                    customer_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deliverables_text = table.Column<string>(type: "text", nullable: false),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    missing_signed_copy_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    our_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    our_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    out_of_scope_text = table.Column<string>(type: "text", nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    planned_end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    previous_version_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_text = table.Column<string>(type: "text", nullable: false),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    void_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_sow_versions", x => x.id);
                    table.UniqueConstraint("ak_project_sow_versions_project_id_id", x => new { x.project_id, x.id });
                    table.UniqueConstraint("ak_project_sow_versions_project_id_sow_id_id", x => new { x.project_id, x.sow_id, x.id });
                    table.CheckConstraint("ck_sow_versions_confirmed", "status <> 'CONFIRMED' OR (confirmation_method IN ('SIGNED_DOCUMENT','EMAIL','OTHER') AND confirmation_date IS NOT NULL AND confirmed_by_user_id IS NOT NULL AND confirmed_at IS NOT NULL)");
                    table.CheckConstraint("ck_sow_versions_dates", "planned_start_date IS NULL OR planned_end_date IS NULL OR planned_start_date <= planned_end_date");
                    table.CheckConstraint("ck_sow_versions_number", "version_number > 0");
                    table.CheckConstraint("ck_sow_versions_status", "status IN ('DRAFT','PENDING_CONFIRMATION','CONFIRMED','CANCELLED','VOIDED')");
                    table.ForeignKey(
                        name: "fk_project_sow_versions_asp_net_users_confirmed_by_user_id",
                        column: x => x.confirmed_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sow_versions_asp_net_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sow_versions_asp_net_users_voided_by_user_id",
                        column: x => x.voided_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sow_versions_project_contract_addenda_project_id_ba",
                        columns: x => new { x.project_id, x.basis_addendum_id },
                        principalTable: "project_contract_addenda",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sow_versions_project_sow_versions_project_id_sow_id",
                        columns: x => new { x.project_id, x.sow_id, x.previous_version_id },
                        principalTable: "project_sow_versions",
                        principalColumns: new[] { "project_id", "sow_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_sows",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    current_version_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    normalized_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_sows", x => x.id);
                    table.UniqueConstraint("ak_project_sows_project_id_id", x => new { x.project_id, x.id });
                    table.ForeignKey(
                        name: "fk_project_sows_project_contracts_project_id",
                        column: x => x.project_id,
                        principalTable: "project_contracts",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_sows_project_sow_versions_project_id_current_versio",
                        columns: x => new { x.project_id, x.current_version_id },
                        principalTable: "project_sow_versions",
                        principalColumns: new[] { "project_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_progress_histories_summary",
                table: "project_progress_histories",
                sql: "summary ~ '[^[:space:]]'");

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_project_id_final_acceptance_id",
                table: "project_phases",
                columns: new[] { "project_id", "final_acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_project_id_source_acceptance_id",
                table: "project_phase_finances",
                columns: new[] { "project_id", "source_acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_project_id_source_addendum_id",
                table: "project_phase_finances",
                columns: new[] { "project_id", "source_addendum_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phase_finances_accepted_amount_cumulative",
                table: "project_phase_finances",
                sql: "accepted_amount_cumulative >= 0 AND accepted_amount_cumulative <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phase_finances_allocated_value",
                table: "project_phase_finances",
                sql: "allocated_value >= 0 AND allocated_value <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_phase_finances_expected_payment_amount",
                table: "project_phase_finances",
                sql: "expected_payment_amount >= 0 AND expected_payment_amount <> 'NaN'::numeric");

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_project_id_source_acceptance_id",
                table: "project_finances",
                columns: new[] { "project_id", "source_acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_project_id_source_addendum_id",
                table: "project_finances",
                columns: new[] { "project_id", "source_addendum_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_accepted_amount_cumulative",
                table: "project_finances",
                sql: "accepted_amount_cumulative >= 0 AND accepted_amount_cumulative <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_manual_required_costs",
                table: "project_finances",
                sql: "snapshot_source <> 'LEGACY_MANUAL' OR (budget_cost IS NOT NULL AND actual_cost_cumulative IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_project_contracts_confirmed_by_user_id",
                table: "project_contracts",
                column: "confirmed_by_user_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_contracts_number_name",
                table: "project_contracts",
                sql: "contract_number ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_addenda_project_id_acceptance_id",
                table: "project_acceptance_addenda",
                columns: new[] { "project_id", "acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_addenda_project_id_addendum_id",
                table: "project_acceptance_addenda",
                columns: new[] { "project_id", "addendum_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_files_attached_by_user_id",
                table: "project_acceptance_files",
                column: "attached_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_files_file_attachment_id",
                table: "project_acceptance_files",
                column: "file_attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_files_project_id_acceptance_id",
                table: "project_acceptance_files",
                columns: new[] { "project_id", "acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_phase_sows_project_id_acceptance_id_phas",
                table: "project_acceptance_phase_sows",
                columns: new[] { "project_id", "acceptance_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_phase_sows_project_id_sow_version_id_pha",
                table: "project_acceptance_phase_sows",
                columns: new[] { "project_id", "sow_version_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_phases_phase_id",
                table: "project_acceptance_phases",
                column: "phase_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptance_phases_project_id_phase_id",
                table: "project_acceptance_phases",
                columns: new[] { "project_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptances_confirmed_by_user_id",
                table: "project_acceptances",
                column: "confirmed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptances_owner_user_id",
                table: "project_acceptances",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptances_project_id_normalized_number",
                table: "project_acceptances",
                columns: new[] { "project_id", "normalized_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptances_project_id_replaces_acceptance_id",
                table: "project_acceptances",
                columns: new[] { "project_id", "replaces_acceptance_id" },
                unique: true,
                filter: "status = 'SIGNED' AND replaces_acceptance_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptances_project_id_status_acceptance_date",
                table: "project_acceptances",
                columns: new[] { "project_id", "status", "acceptance_date" });

            migrationBuilder.CreateIndex(
                name: "ix_project_acceptances_voided_by_user_id",
                table: "project_acceptances",
                column: "voided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_addendum_files_attached_by_user_id",
                table: "project_addendum_files",
                column: "attached_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_addendum_files_file_attachment_id",
                table: "project_addendum_files",
                column: "file_attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_addendum_files_project_id_addendum_id",
                table: "project_addendum_files",
                columns: new[] { "project_id", "addendum_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_confirmed_by_user_id",
                table: "project_contract_addenda",
                column: "confirmed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_owner_user_id",
                table: "project_contract_addenda",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_project_id_application_order",
                table: "project_contract_addenda",
                columns: new[] { "project_id", "application_order" },
                unique: true,
                filter: "replaces_addendum_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_project_id_normalized_number",
                table: "project_contract_addenda",
                columns: new[] { "project_id", "normalized_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_project_id_replaces_addendum_id",
                table: "project_contract_addenda",
                columns: new[] { "project_id", "replaces_addendum_id" },
                unique: true,
                filter: "status = 'SIGNED' AND replaces_addendum_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_project_id_status_effective_date",
                table: "project_contract_addenda",
                columns: new[] { "project_id", "status", "effective_date" });

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addenda_voided_by_user_id",
                table: "project_contract_addenda",
                column: "voided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addendum_phases_phase_id",
                table: "project_contract_addendum_phases",
                column: "phase_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addendum_phases_project_id_addendum_id",
                table: "project_contract_addendum_phases",
                columns: new[] { "project_id", "addendum_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_addendum_phases_project_id_phase_id",
                table: "project_contract_addendum_phases",
                columns: new[] { "project_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_files_attached_by_user_id",
                table: "project_contract_files",
                column: "attached_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contract_files_file_attachment_id",
                table: "project_contract_files",
                column: "file_attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_version_files_attached_by_user_id",
                table: "project_sow_version_files",
                column: "attached_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_version_files_file_attachment_id",
                table: "project_sow_version_files",
                column: "file_attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_version_files_project_id_sow_version_id",
                table: "project_sow_version_files",
                columns: new[] { "project_id", "sow_version_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_version_phases_phase_id",
                table: "project_sow_version_phases",
                column: "phase_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_version_phases_project_id_phase_id",
                table: "project_sow_version_phases",
                columns: new[] { "project_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_confirmed_by_user_id",
                table: "project_sow_versions",
                column: "confirmed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_owner_user_id",
                table: "project_sow_versions",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_project_id_basis_addendum_id",
                table: "project_sow_versions",
                columns: new[] { "project_id", "basis_addendum_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_project_id_sow_id_previous_version_id",
                table: "project_sow_versions",
                columns: new[] { "project_id", "sow_id", "previous_version_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_sow_id",
                table: "project_sow_versions",
                column: "sow_id",
                unique: true,
                filter: "status IN ('DRAFT','PENDING_CONFIRMATION') AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_sow_id_version_number",
                table: "project_sow_versions",
                columns: new[] { "sow_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_sow_versions_voided_by_user_id",
                table: "project_sow_versions",
                column: "voided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_sows_project_id_current_version_id",
                table: "project_sows",
                columns: new[] { "project_id", "current_version_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_sows_project_id_normalized_number",
                table: "project_sows",
                columns: new[] { "project_id", "normalized_number" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_project_contracts_asp_net_users_confirmed_by_user_id",
                table: "project_contracts",
                column: "confirmed_by_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_finances_project_acceptances_project_id_source_acce",
                table: "project_finances",
                columns: new[] { "project_id", "source_acceptance_id" },
                principalTable: "project_acceptances",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_finances_project_contract_addenda_project_id_source",
                table: "project_finances",
                columns: new[] { "project_id", "source_addendum_id" },
                principalTable: "project_contract_addenda",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_phase_finances_project_acceptances_project_id_sourc",
                table: "project_phase_finances",
                columns: new[] { "project_id", "source_acceptance_id" },
                principalTable: "project_acceptances",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_phase_finances_project_contract_addenda_project_id_",
                table: "project_phase_finances",
                columns: new[] { "project_id", "source_addendum_id" },
                principalTable: "project_contract_addenda",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_phases_project_acceptances_project_id_final_accepta",
                table: "project_phases",
                columns: new[] { "project_id", "final_acceptance_id" },
                principalTable: "project_acceptances",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_acceptance_phase_sows_project_sow_version_phases_pr",
                table: "project_acceptance_phase_sows",
                columns: new[] { "project_id", "sow_version_id", "phase_id" },
                principalTable: "project_sow_version_phases",
                principalColumns: new[] { "project_id", "sow_version_id", "phase_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_sow_version_files_project_sow_versions_project_id_s",
                table: "project_sow_version_files",
                columns: new[] { "project_id", "sow_version_id" },
                principalTable: "project_sow_versions",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_sow_version_phases_project_sow_versions_project_id_",
                table: "project_sow_version_phases",
                columns: new[] { "project_id", "sow_version_id" },
                principalTable: "project_sow_versions",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_sow_versions_project_sows_project_id_sow_id",
                table: "project_sow_versions",
                columns: new[] { "project_id", "sow_id" },
                principalTable: "project_sows",
                principalColumns: new[] { "project_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS prevent_project_reporting_changes();
                CREATE FUNCTION project_contract_effective_addenda(p_project_id bigint, p_as_of date)
                RETURNS SETOF project_contract_addenda LANGUAGE sql STABLE AS $function$
                    SELECT a.* FROM project_contract_addenda a
                    WHERE a.project_id = p_project_id AND a.deleted_at IS NULL AND a.status = 'SIGNED'
                      AND a.effective_date <= p_as_of
                      AND NOT EXISTS (
                        SELECT 1 FROM project_contract_addenda n
                        WHERE n.project_id = a.project_id AND n.replaces_addendum_id = a.id
                          AND n.deleted_at IS NULL AND n.status = 'SIGNED' AND n.effective_date <= p_as_of
                      );
                $function$;

                CREATE FUNCTION project_contract_current_value(p_project_id bigint)
                RETURNS numeric LANGUAGE sql STABLE AS $function$
                    SELECT c.contract_value + COALESCE((
                        SELECT SUM(a.value_delta) FROM project_contract_effective_addenda(
                            p_project_id, (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Ho_Chi_Minh')::date) a
                    ), 0) FROM project_contracts c WHERE c.project_id = p_project_id;
                $function$;

                CREATE FUNCTION project_contract_current_tax(p_project_id bigint)
                RETURNS numeric LANGUAGE sql STABLE AS $function$
                    SELECT CASE WHEN c.tax_amount IS NULL OR EXISTS (
                        SELECT 1 FROM project_contract_effective_addenda(
                            p_project_id, (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Ho_Chi_Minh')::date) a
                        WHERE a.affects_tax AND a.tax_delta IS NULL
                    ) THEN NULL ELSE c.tax_amount + COALESCE((
                        SELECT SUM(a.tax_delta) FROM project_contract_effective_addenda(
                            p_project_id, (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Ho_Chi_Minh')::date) a WHERE a.affects_tax
                    ), 0) END FROM project_contracts c WHERE c.project_id = p_project_id;
                $function$;

                ALTER TABLE project_contract_files ADD CONSTRAINT fk_contract_files_private_owner
                    FOREIGN KEY (project_id, file_attachment_id) REFERENCES file_attachments(owner_project_id, id);
                ALTER TABLE project_addendum_files ADD CONSTRAINT fk_addendum_files_private_owner
                    FOREIGN KEY (project_id, file_attachment_id) REFERENCES file_attachments(owner_project_id, id);
                ALTER TABLE project_sow_version_files ADD CONSTRAINT fk_sow_files_private_owner
                    FOREIGN KEY (project_id, file_attachment_id) REFERENCES file_attachments(owner_project_id, id);
                ALTER TABLE project_acceptance_files ADD CONSTRAINT fk_acceptance_files_private_owner
                    FOREIGN KEY (project_id, file_attachment_id) REFERENCES file_attachments(owner_project_id, id);
                ALTER TABLE project_phases ADD CONSTRAINT fk_phase_final_acceptance_line
                    FOREIGN KEY (project_id, final_acceptance_id, id) REFERENCES project_acceptance_phases(project_id, acceptance_id, phase_id);
                ALTER TABLE project_sows ADD CONSTRAINT fk_sow_current_version_owner
                    FOREIGN KEY (project_id, id, current_version_id) REFERENCES project_sow_versions(project_id, sow_id, id);
                """);
        }
    }
}

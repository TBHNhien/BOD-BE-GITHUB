using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectDossierLevelTwo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_project_phases_phase_id",
                table: "project_phase_finances");

            migrationBuilder.AddColumn<string>(
                name: "last_change_reason",
                table: "projects",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "revision",
                table: "projects",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "blocker_summary",
                table: "project_phases",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "final_acceptance_id",
                table: "project_phases",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "next_action",
                table: "project_phases",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "next_action_due_date",
                table: "project_phases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "owner_user_id",
                table: "project_phases",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "situation_updated_at",
                table: "project_phases",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "situation_updated_by_user_id",
                table: "project_phases",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "change_set_id",
                table: "project_phase_finances",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "project_phase_finances",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "VND");

            migrationBuilder.AddColumn<string>(
                name: "expected_payment_condition",
                table: "project_phase_finances",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_manual_updated_at",
                table: "project_phase_finances",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "last_manual_updated_by_user_id",
                table: "project_phase_finances",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "project_id",
                table: "project_phase_finances",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "project_revision",
                table: "project_phase_finances",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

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

            migrationBuilder.AddColumn<string>(
                name: "update_origin",
                table: "project_phase_finances",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "MANUAL");

            migrationBuilder.AddColumn<Guid>(
                name: "change_set_id",
                table: "project_finances",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "project_revision",
                table: "project_finances",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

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

            migrationBuilder.AddColumn<DateOnly>(
                name: "terms_as_of_date",
                table: "project_finances",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "update_origin",
                table: "project_finances",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "MANUAL");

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

            migrationBuilder.AddColumn<long>(
                name: "owner_user_id",
                table: "project_contracts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "access_scope",
                table: "file_attachments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "SHARED");

            migrationBuilder.AddColumn<long>(
                name: "owner_project_id",
                table: "file_attachments",
                type: "bigint",
                nullable: true);

            // Legacy phase snapshots did not store ProjectId or Currency. Populate the
            // new metadata before validating the composite FK; keep every amount and
            // original audit field intact, including cancelled/soft-deleted projects.
            // Only the named append-only trigger is suspended, within EF's migration
            // transaction, so failure rolls back both the data and trigger state.
            migrationBuilder.Sql("""
                ALTER TABLE project_phase_finances DISABLE TRIGGER project_phase_finances_append_only;

                UPDATE project_phase_finances AS finance
                SET project_id = phase.project_id,
                    currency = COALESCE(contract.currency, (
                        SELECT project_finance.currency
                        FROM project_finances AS project_finance
                        WHERE project_finance.project_id = phase.project_id
                          AND project_finance.recorded_at <= finance.recorded_at
                        ORDER BY project_finance.recorded_at DESC, project_finance.id DESC
                        LIMIT 1
                    ), 'VND')
                FROM project_phases AS phase
                LEFT JOIN project_contracts AS contract ON contract.project_id = phase.project_id
                WHERE finance.phase_id = phase.id;

                ALTER TABLE project_phase_finances ENABLE TRIGGER project_phase_finances_append_only;
                """);

            migrationBuilder.AddUniqueConstraint(
                name: "ak_project_phases_project_id_id",
                table: "project_phases",
                columns: new[] { "project_id", "id" });

            migrationBuilder.CreateTable(
                name: "project_acceptances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    normalized_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    acceptance_date = table.Column<DateOnly>(type: "date", nullable: true),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    result_summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    open_issues = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    reported_cumulative_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    replaces_acceptance_id = table.Column<long>(type: "bigint", nullable: true),
                    our_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    our_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    missing_signed_copy_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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
                    number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    normalized_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: true),
                    application_order = table.Column<int>(type: "integer", nullable: false),
                    affects_scope = table.Column<bool>(type: "boolean", nullable: false),
                    affects_value = table.Column<bool>(type: "boolean", nullable: false),
                    affects_tax = table.Column<bool>(type: "boolean", nullable: false),
                    affects_schedule = table.Column<bool>(type: "boolean", nullable: false),
                    affects_payment_terms = table.Column<bool>(type: "boolean", nullable: false),
                    affects_other = table.Column<bool>(type: "boolean", nullable: false),
                    change_summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    value_delta = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    tax_delta = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    new_expiry_date = table.Column<DateOnly>(type: "date", nullable: true),
                    new_payment_terms = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    affected_scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    replaces_addendum_id = table.Column<long>(type: "bigint", nullable: true),
                    our_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    our_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    missing_signed_copy_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                    value_kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    accepted_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    completes_phase_scope = table.Column<bool>(type: "boolean", nullable: false),
                    remaining_issues = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    issue_due_date = table.Column<DateOnly>(type: "date", nullable: true)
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
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                    file_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    caption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    attached_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    previous_version_id = table.Column<long>(type: "bigint", nullable: true),
                    basis_addendum_id = table.Column<long>(type: "bigint", nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    scope_text = table.Column<string>(type: "text", nullable: false),
                    out_of_scope_text = table.Column<string>(type: "text", nullable: true),
                    deliverables_text = table.Column<string>(type: "text", nullable: false),
                    acceptance_criteria_text = table.Column<string>(type: "text", nullable: false),
                    customer_responsibilities_text = table.Column<string>(type: "text", nullable: true),
                    planned_start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    confirmation_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    confirmation_date = table.Column<DateOnly>(type: "date", nullable: true),
                    confirmation_description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    signed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    our_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    our_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    customer_signer_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    missing_signed_copy_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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
                    number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    normalized_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    current_version_id = table.Column<long>(type: "bigint", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_owner_user_id",
                table: "project_phases",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_project_id_final_acceptance_id",
                table: "project_phases",
                columns: new[] { "project_id", "final_acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phases_situation_updated_by_user_id",
                table: "project_phases",
                column: "situation_updated_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_last_manual_updated_by_user_id",
                table: "project_phase_finances",
                column: "last_manual_updated_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_project_id_phase_id",
                table: "project_phase_finances",
                columns: new[] { "project_id", "phase_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_project_id_source_acceptance_id",
                table: "project_phase_finances",
                columns: new[] { "project_id", "source_acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_phase_finances_project_id_source_addendum_id",
                table: "project_phase_finances",
                columns: new[] { "project_id", "source_addendum_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_project_id_source_acceptance_id",
                table: "project_finances",
                columns: new[] { "project_id", "source_acceptance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_project_id_source_addendum_id",
                table: "project_finances",
                columns: new[] { "project_id", "source_addendum_id" });

            migrationBuilder.CreateIndex(
                name: "ix_project_contracts_confirmed_by_user_id",
                table: "project_contracts",
                column: "confirmed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_contracts_owner_user_id",
                table: "project_contracts",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_attachments_owner_project_id_id",
                table: "file_attachments",
                columns: new[] { "owner_project_id", "id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND storage_type = 'ProjectPrivate')");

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
                name: "fk_file_attachments_projects_owner_project_id",
                table: "file_attachments",
                column: "owner_project_id",
                principalTable: "projects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_contracts_asp_net_users_confirmed_by_user_id",
                table: "project_contracts",
                column: "confirmed_by_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_contracts_asp_net_users_owner_user_id",
                table: "project_contracts",
                column: "owner_user_id",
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
                name: "fk_project_phase_finances_asp_net_users_last_manual_updated_by_u",
                table: "project_phase_finances",
                column: "last_manual_updated_by_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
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
                name: "fk_project_phase_finances_project_phases_project_id_phase_id",
                table: "project_phase_finances",
                columns: new[] { "project_id", "phase_id" },
                principalTable: "project_phases",
                principalColumns: new[] { "project_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_project_phases_asp_net_users_owner_user_id",
                table: "project_phases",
                column: "owner_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_project_phases_asp_net_users_situation_updated_by_user_id",
                table: "project_phases",
                column: "situation_updated_by_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                    IF EXISTS (SELECT FROM project_contract_addenda) OR EXISTS (SELECT FROM project_sows)
                       OR EXISTS (SELECT FROM project_acceptances)
                       OR EXISTS (SELECT FROM file_attachments WHERE access_scope = 'PROJECT_PRIVATE') THEN
                        RAISE EXCEPTION 'Cannot roll back Project Dossier while document records exist';
                    END IF;
                END
                $guard$;
                ALTER TABLE project_phases DROP CONSTRAINT fk_phase_final_acceptance_line;
                ALTER TABLE project_sows DROP CONSTRAINT fk_sow_current_version_owner;
                DROP FUNCTION project_contract_current_tax(bigint);
                DROP FUNCTION project_contract_current_value(bigint);
                DROP FUNCTION project_contract_effective_addenda(bigint, date);
                """);
            migrationBuilder.DropForeignKey(
                name: "fk_file_attachments_projects_owner_project_id",
                table: "file_attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_project_contracts_asp_net_users_confirmed_by_user_id",
                table: "project_contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_project_contracts_asp_net_users_owner_user_id",
                table: "project_contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_project_finances_project_acceptances_project_id_source_acce",
                table: "project_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_finances_project_contract_addenda_project_id_source",
                table: "project_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_asp_net_users_last_manual_updated_by_u",
                table: "project_phase_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_project_acceptances_project_id_sourc",
                table: "project_phase_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_project_contract_addenda_project_id_",
                table: "project_phase_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phase_finances_project_phases_project_id_phase_id",
                table: "project_phase_finances");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phases_asp_net_users_owner_user_id",
                table: "project_phases");

            migrationBuilder.DropForeignKey(
                name: "fk_project_phases_asp_net_users_situation_updated_by_user_id",
                table: "project_phases");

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

            migrationBuilder.DropUniqueConstraint(
                name: "ak_project_phases_project_id_id",
                table: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_project_phases_owner_user_id",
                table: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_project_phases_project_id_final_acceptance_id",
                table: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_project_phases_situation_updated_by_user_id",
                table: "project_phases");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_last_manual_updated_by_user_id",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_project_id_phase_id",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_project_id_source_acceptance_id",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_phase_finances_project_id_source_addendum_id",
                table: "project_phase_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_finances_project_id_source_acceptance_id",
                table: "project_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_finances_project_id_source_addendum_id",
                table: "project_finances");

            migrationBuilder.DropIndex(
                name: "ix_project_contracts_confirmed_by_user_id",
                table: "project_contracts");

            migrationBuilder.DropIndex(
                name: "ix_project_contracts_owner_user_id",
                table: "project_contracts");

            migrationBuilder.DropIndex(
                name: "ix_file_attachments_owner_project_id_id",
                table: "file_attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.DropColumn(
                name: "last_change_reason",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "revision",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "blocker_summary",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "final_acceptance_id",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "next_action",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "next_action_due_date",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "owner_user_id",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "situation_updated_at",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "situation_updated_by_user_id",
                table: "project_phases");

            migrationBuilder.DropColumn(
                name: "change_set_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "expected_payment_condition",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "last_manual_updated_at",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "last_manual_updated_by_user_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "project_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "project_revision",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "source_acceptance_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "source_addendum_id",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "update_origin",
                table: "project_phase_finances");

            migrationBuilder.DropColumn(
                name: "change_set_id",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "project_revision",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "source_acceptance_id",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "source_addendum_id",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "terms_as_of_date",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "update_origin",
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

            migrationBuilder.DropColumn(
                name: "owner_user_id",
                table: "project_contracts");

            migrationBuilder.DropColumn(
                name: "access_scope",
                table: "file_attachments");

            migrationBuilder.DropColumn(
                name: "owner_project_id",
                table: "file_attachments");

            migrationBuilder.AddForeignKey(
                name: "fk_project_phase_finances_project_phases_phase_id",
                table: "project_phase_finances",
                column: "phase_id",
                principalTable: "project_phases",
                principalColumn: "id");
        }
    }
}

using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBodDashboardTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "industries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_industries", x => x.id);
                    table.CheckConstraint("ck_industries_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                });

            migrationBuilder.CreateTable(
                name: "partners",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    partner_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    contact_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_partners", x => x.id);
                    table.CheckConstraint("ck_partners_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_partners_type_status", "partner_type ~ '[^[:space:]]' AND status ~ '[^[:space:]]'");
                });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    pricing_model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    demo_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_products", x => x.id);
                    table.CheckConstraint("ck_products_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_products_status", "status ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_products_application_user_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "projects",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    manager_user_id = table.Column<long>(type: "bigint", nullable: true),
                    architecture_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    technology_stack = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    objective = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    business_value = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    headcount = table.Column<int>(type: "integer", nullable: false),
                    estimated_man_months = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    schedule_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    progress_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    planned_end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_acceptance_date = table.Column<DateOnly>(type: "date", nullable: true),
                    actual_end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_projects", x => x.id);
                    table.CheckConstraint("ck_projects_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_projects_estimated_man_months", "estimated_man_months >= 0 AND estimated_man_months <> 'NaN'::numeric");
                    table.CheckConstraint("ck_projects_headcount", "headcount >= 0");
                    table.CheckConstraint("ck_projects_progress_percent", "progress_percent BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_projects_statuses", "status ~ '[^[:space:]]' AND schedule_status ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_projects_application_user_manager_user_id",
                        column: x => x.manager_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "product_industries",
                columns: table => new
                {
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    industry_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_industries", x => new { x.product_id, x.industry_id });
                    table.ForeignKey(
                        name: "fk_product_industries_industries_industry_id",
                        column: x => x.industry_id,
                        principalTable: "industries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_industries_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_configurations",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    progress_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    delay_warning_days = table.Column<int>(type: "integer", nullable: false),
                    notification_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    extra_settings = table.Column<JsonElement>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_configurations", x => x.project_id);
                    table.CheckConstraint("ck_project_configurations_delay_warning_days", "delay_warning_days >= 0");
                    table.CheckConstraint("ck_project_configurations_progress_method", "progress_method ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_project_configurations_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_finances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    contract_revenue = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    budget_cost = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    actual_cost_cumulative = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    forecast_pn_l = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "VND"),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_finances", x => x.id);
                    table.CheckConstraint("ck_project_finances_actual_cost_cumulative", "actual_cost_cumulative >= 0 AND actual_cost_cumulative <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_finances_budget_cost", "budget_cost >= 0 AND budget_cost <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_finances_contract_revenue", "contract_revenue >= 0 AND contract_revenue <> 'NaN'::numeric");
                    table.CheckConstraint("ck_project_finances_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_project_finances_forecast_pn_l", "forecast_pn_l <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_project_finances_application_user_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_project_finances_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_industries",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    industry_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_industries", x => new { x.project_id, x.industry_id });
                    table.ForeignKey(
                        name: "fk_project_industries_industries_industry_id",
                        column: x => x.industry_id,
                        principalTable: "industries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_project_industries_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_partners",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    partner_id = table.Column<long>(type: "bigint", nullable: false),
                    relation_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_partners", x => new { x.project_id, x.partner_id, x.relation_type });
                    table.CheckConstraint("ck_project_partners_relation_type", "relation_type ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_project_partners_partners_partner_id",
                        column: x => x.partner_id,
                        principalTable: "partners",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_project_partners_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_products",
                columns: table => new
                {
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    relation_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_products", x => new { x.project_id, x.product_id, x.relation_type });
                    table.CheckConstraint("ck_project_products_relation_type", "relation_type ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_project_products_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_project_products_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "project_progress_histories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: false),
                    progress_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    schedule_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    summary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    blockers = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_progress_histories", x => x.id);
                    table.CheckConstraint("ck_project_progress_histories_progress_percent", "progress_percent BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_project_progress_histories_statuses", "status ~ '[^[:space:]]' AND schedule_status ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_project_progress_histories_summary", "summary ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_project_progress_histories_application_user_updated_by_user",
                        column: x => x.updated_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_project_progress_histories_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_industries_code",
                table: "industries",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_partners_code",
                table: "partners",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_industries_industry_id",
                table: "product_industries",
                column: "industry_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_code",
                table: "products",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_owner_user_id",
                table: "products",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_created_by_user_id",
                table: "project_finances",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_finances_project_id_recorded_at_id",
                table: "project_finances",
                columns: new[] { "project_id", "recorded_at", "id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_industries_industry_id",
                table: "project_industries",
                column: "industry_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_partners_partner_id",
                table: "project_partners",
                column: "partner_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_products_product_id",
                table: "project_products",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_progress_histories_project_id_recorded_at",
                table: "project_progress_histories",
                columns: new[] { "project_id", "recorded_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_project_progress_histories_updated_by_user_id",
                table: "project_progress_histories",
                column: "updated_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_projects_code",
                table: "projects",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_projects_manager_user_id",
                table: "projects",
                column: "manager_user_id");

            migrationBuilder.Sql("""
                CREATE FUNCTION prevent_project_finance_snapshot_changes() RETURNS trigger
                LANGUAGE plpgsql AS $function$
                BEGIN
                    RAISE EXCEPTION 'Project finance snapshots are append-only' USING ERRCODE = '55000';
                END;
                $function$;

                CREATE TRIGGER project_finances_append_only
                BEFORE UPDATE OR DELETE ON project_finances
                FOR EACH ROW EXECUTE FUNCTION prevent_project_finance_snapshot_changes();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_industries");

            migrationBuilder.DropTable(
                name: "project_configurations");

            migrationBuilder.DropTable(
                name: "project_finances");

            migrationBuilder.Sql("DROP FUNCTION prevent_project_finance_snapshot_changes();");

            migrationBuilder.DropTable(
                name: "project_industries");

            migrationBuilder.DropTable(
                name: "project_partners");

            migrationBuilder.DropTable(
                name: "project_products");

            migrationBuilder.DropTable(
                name: "project_progress_histories");

            migrationBuilder.DropTable(
                name: "industries");

            migrationBuilder.DropTable(
                name: "partners");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropTable(
                name: "projects");
        }
    }
}

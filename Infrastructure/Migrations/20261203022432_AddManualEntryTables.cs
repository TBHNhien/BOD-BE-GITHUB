using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddManualEntryTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "monthly_metric_sheets",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    section = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    closing_status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_monthly_metric_sheets", x => x.id);
                    table.CheckConstraint("ck_monthly_metric_sheets_closing_status", "closing_status IS NULL OR section = 'BALANCE_SHEET'");
                    table.CheckConstraint("ck_monthly_metric_sheets_period", "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1");
                });

            migrationBuilder.CreateTable(
                name: "payment_milestones",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<long>(type: "bigint", nullable: true),
                    project_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    title = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    paid_date = table.Column<DateOnly>(type: "date", nullable: true),
                    paid_amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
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
                    table.PrimaryKey("pk_payment_milestones", x => x.id);
                    table.CheckConstraint("ck_payment_milestones_amounts", "amount >= 0 AND amount <> 'NaN'::numeric AND paid_amount >= 0 AND paid_amount <> 'NaN'::numeric");
                    table.CheckConstraint("ck_payment_milestones_dates", "isfinite(due_date) AND (paid_date IS NULL OR isfinite(paid_date))");
                    table.CheckConstraint("ck_payment_milestones_names", "project_name ~ '[^[:space:]]' AND title ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_payment_milestones_paid", "status <> 'PAID' OR paid_date IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_payment_milestones_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "planned_expenses",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    approval_status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    decided_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    decided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("pk_planned_expenses", x => x.id);
                    table.CheckConstraint("ck_planned_expenses_amount", "amount >= 0 AND amount <> 'NaN'::numeric");
                    table.CheckConstraint("ck_planned_expenses_due_date", "isfinite(due_date)");
                    table.CheckConstraint("ck_planned_expenses_title", "title ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_planned_expenses_company_expense_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "company_expense_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "saas_subscriptions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: true),
                    product_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    customer_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    plan_tier = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    mrr = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    renewed_at = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("pk_saas_subscriptions", x => x.id);
                    table.CheckConstraint("ck_saas_subscriptions_dates", "isfinite(start_date) AND (end_date IS NULL OR (isfinite(end_date) AND end_date >= start_date)) AND (renewed_at IS NULL OR (isfinite(renewed_at) AND renewed_at >= start_date))");
                    table.CheckConstraint("ck_saas_subscriptions_mrr", "mrr >= 0 AND mrr <> 'NaN'::numeric");
                    table.CheckConstraint("ck_saas_subscriptions_names", "product_name ~ '[^[:space:]]' AND customer_name ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_saas_subscriptions_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "monthly_metric_values",
                columns: table => new
                {
                    sheet_id = table.Column<long>(type: "bigint", nullable: false),
                    metric_code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_monthly_metric_values", x => new { x.sheet_id, x.metric_code });
                    table.CheckConstraint("ck_monthly_metric_values_value", "value <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_monthly_metric_values_monthly_metric_sheets_sheet_id",
                        column: x => x.sheet_id,
                        principalTable: "monthly_metric_sheets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_monthly_metric_sheets_period_start_section",
                table: "monthly_metric_sheets",
                columns: new[] { "period_start", "section" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_milestones_due_date",
                table: "payment_milestones",
                column: "due_date");

            migrationBuilder.CreateIndex(
                name: "ix_payment_milestones_project_id",
                table: "payment_milestones",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_milestones_status",
                table: "payment_milestones",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_planned_expenses_approval_status",
                table: "planned_expenses",
                column: "approval_status");

            migrationBuilder.CreateIndex(
                name: "ix_planned_expenses_category_id",
                table: "planned_expenses",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_planned_expenses_due_date",
                table: "planned_expenses",
                column: "due_date");

            migrationBuilder.CreateIndex(
                name: "ix_saas_subscriptions_product_id",
                table: "saas_subscriptions",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_subscriptions_start_date",
                table: "saas_subscriptions",
                column: "start_date");

            migrationBuilder.CreateIndex(
                name: "ix_saas_subscriptions_status",
                table: "saas_subscriptions",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "monthly_metric_values");

            migrationBuilder.DropTable(
                name: "payment_milestones");

            migrationBuilder.DropTable(
                name: "planned_expenses");

            migrationBuilder.DropTable(
                name: "saas_subscriptions");

            migrationBuilder.DropTable(
                name: "monthly_metric_sheets");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_SaasContracts_table : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_billing_cycle",
                table: "saas_subscriptions");

            migrationBuilder.DropIndex(
                name: "ix_crm_opportunities_saas_subscription_id",
                table: "crm_opportunities");

            migrationBuilder.AddColumn<decimal>(
                name: "initial_cost",
                table: "products",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "initial_cost_date",
                table: "products",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "initial_cost_note",
                table: "products",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "cost",
                table: "crm_opportunities",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cost_note",
                table: "crm_opportunities",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "saas_contracts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    opportunity_id = table.Column<long>(type: "bigint", nullable: true),
                    subscription_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    partner_id = table.Column<long>(type: "bigint", nullable: false),
                    contract_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    signed_at = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    billing_cycle = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "MONTHLY"),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "VND"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "CONFIRMED"),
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
                    table.PrimaryKey("pk_saas_contracts", x => x.id);
                    table.CheckConstraint("ck_saas_contracts_billing_cycle", "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY','ONE_TIME')");
                    table.CheckConstraint("ck_saas_contracts_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_saas_contracts_dates", "isfinite(signed_at) AND (start_date IS NULL OR isfinite(start_date)) AND (end_date IS NULL OR (isfinite(end_date) AND (start_date IS NULL OR end_date >= start_date)))");
                    table.CheckConstraint("ck_saas_contracts_status", "status IN ('CONFIRMED','CANCELED')");
                    table.CheckConstraint("ck_saas_contracts_value", "contract_value >= 0 AND contract_value <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_saas_contracts_crm_opportunities_opportunity_id",
                        column: x => x.opportunity_id,
                        principalTable: "crm_opportunities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_saas_contracts_partners_partner_id",
                        column: x => x.partner_id,
                        principalTable: "partners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_saas_contracts_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_saas_contracts_saas_subscriptions_subscription_id",
                        column: x => x.subscription_id,
                        principalTable: "saas_subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "saas_payment_schedules",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    contract_id = table.Column<long>(type: "bigint", nullable: false),
                    title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    service_from = table.Column<DateOnly>(type: "date", nullable: true),
                    service_to = table.Column<DateOnly>(type: "date", nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_saas_payment_schedules", x => x.id);
                    table.CheckConstraint("ck_saas_payment_schedules_amount", "amount > 0 AND amount <> 'NaN'::numeric");
                    table.CheckConstraint("ck_saas_payment_schedules_dates", "isfinite(due_date) AND (service_from IS NULL OR isfinite(service_from)) AND (service_to IS NULL OR (isfinite(service_to) AND (service_from IS NULL OR service_to >= service_from)))");
                    table.CheckConstraint("ck_saas_payment_schedules_title", "title ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_saas_payment_schedules_saas_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "saas_contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "saas_receipts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    payment_schedule_id = table.Column<long>(type: "bigint", nullable: false),
                    received_date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_voided = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    voided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    voided_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_saas_receipts", x => x.id);
                    table.CheckConstraint("ck_saas_receipts_amount", "amount > 0 AND amount <> 'NaN'::numeric");
                    table.CheckConstraint("ck_saas_receipts_received_date", "isfinite(received_date)");
                    table.ForeignKey(
                        name: "fk_saas_receipts_saas_payment_schedules_payment_schedule_id",
                        column: x => x.payment_schedule_id,
                        principalTable: "saas_payment_schedules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_billing_cycle",
                table: "saas_subscriptions",
                sql: "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY','ONE_TIME')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_initial_cost",
                table: "products",
                sql: "(initial_cost IS NULL OR (initial_cost >= 0 AND initial_cost <> 'NaN'::numeric AND initial_cost_date IS NOT NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_initial_cost_date",
                table: "products",
                sql: "initial_cost_date IS NULL OR isfinite(initial_cost_date)");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_saas_subscription_id",
                table: "crm_opportunities",
                column: "saas_subscription_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_crm_opportunities_cost_non_negative",
                table: "crm_opportunities",
                sql: "cost IS NULL OR (cost >= 0 AND cost <> 'NaN'::numeric)");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_opportunity_id",
                table: "saas_contracts",
                column: "opportunity_id",
                unique: true,
                filter: "opportunity_id IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_partner_id",
                table: "saas_contracts",
                column: "partner_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_product_id",
                table: "saas_contracts",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_signed_at",
                table: "saas_contracts",
                column: "signed_at");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_status",
                table: "saas_contracts",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_subscription_id",
                table: "saas_contracts",
                column: "subscription_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_payment_schedules_contract_id",
                table: "saas_payment_schedules",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_payment_schedules_due_date",
                table: "saas_payment_schedules",
                column: "due_date");

            migrationBuilder.CreateIndex(
                name: "ix_saas_receipts_is_voided",
                table: "saas_receipts",
                column: "is_voided");

            migrationBuilder.CreateIndex(
                name: "ix_saas_receipts_payment_schedule_id",
                table: "saas_receipts",
                column: "payment_schedule_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_receipts_received_date",
                table: "saas_receipts",
                column: "received_date");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "saas_receipts");

            migrationBuilder.DropTable(
                name: "saas_payment_schedules");

            migrationBuilder.DropTable(
                name: "saas_contracts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_billing_cycle",
                table: "saas_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_initial_cost",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_initial_cost_date",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_crm_opportunities_saas_subscription_id",
                table: "crm_opportunities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_crm_opportunities_cost_non_negative",
                table: "crm_opportunities");

            migrationBuilder.DropColumn(
                name: "initial_cost",
                table: "products");

            migrationBuilder.DropColumn(
                name: "initial_cost_date",
                table: "products");

            migrationBuilder.DropColumn(
                name: "initial_cost_note",
                table: "products");

            migrationBuilder.DropColumn(
                name: "cost",
                table: "crm_opportunities");

            migrationBuilder.DropColumn(
                name: "cost_note",
                table: "crm_opportunities");

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_billing_cycle",
                table: "saas_subscriptions",
                sql: "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY')");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_saas_subscription_id",
                table: "crm_opportunities",
                column: "saas_subscription_id",
                unique: true,
                filter: "saas_subscription_id IS NOT NULL AND deleted_at IS NULL");
        }
    }
}

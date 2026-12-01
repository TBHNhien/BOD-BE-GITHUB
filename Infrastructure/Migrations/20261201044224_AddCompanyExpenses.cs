using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "company_expenses",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    period_type = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: true),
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
                    table.PrimaryKey("pk_company_expenses", x => x.id);
                    table.CheckConstraint("ck_company_expenses_amount", "amount >= 0 AND amount <> 'NaN'::numeric");
                    table.CheckConstraint("ck_company_expenses_category", "category IN ('PERSONNEL', 'INFRASTRUCTURE_CLOUD', 'EQUIPMENT_IOT', 'OPERATIONS', 'OTHER')");
                    table.CheckConstraint("ck_company_expenses_other_notes", "category <> 'OTHER' OR amount IS NULL OR amount = 0 OR COALESCE(notes, '') ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_company_expenses_period", "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1 AND (period_type = 'MONTH' OR (period_type = 'YEAR' AND EXTRACT(MONTH FROM period_start) = 1))");
                });

            migrationBuilder.CreateIndex(
                name: "ix_company_expenses_period_type_period_start_category",
                table: "company_expenses",
                columns: new[] { "period_type", "period_start", "category" },
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "company_expenses");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductAiTierCosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "cached_input_cost",
                table: "product_ai_usages",
                type: "numeric(19,6)",
                precision: 19,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "input_cost",
                table: "product_ai_usages",
                type: "numeric(19,6)",
                precision: 19,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "output_cost",
                table: "product_ai_usages",
                type: "numeric(19,6)",
                precision: 19,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "cached_input_price_per_million",
                table: "product_ai_models",
                type: "numeric(19,6)",
                precision: 19,
                scale: 6,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_product_ai_usages_tier_costs",
                table: "product_ai_usages",
                sql: "input_cost >= 0 AND input_cost <> 'NaN'::numeric AND cached_input_cost >= 0 AND cached_input_cost <> 'NaN'::numeric AND output_cost >= 0 AND output_cost <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_product_ai_models_cached_input_price",
                table: "product_ai_models",
                sql: "cached_input_price_per_million IS NULL OR (cached_input_price_per_million >= 0 AND cached_input_price_per_million <> 'NaN'::numeric)");

            migrationBuilder.Sql(
                """
                WITH calc AS (
                    SELECT
                        u.id,
                        u.cost,
                        u.input_tokens,
                        u.cached_input_tokens,
                        u.output_tokens,
                        ROUND(u.input_tokens * COALESCE(m.input_price_per_million, 0) / 1000000.0, 6) AS raw_in,
                        ROUND(u.cached_input_tokens * COALESCE(m.cached_input_price_per_million, 0) / 1000000.0, 6) AS raw_cached,
                        ROUND(u.output_tokens * COALESCE(m.output_price_per_million, 0) / 1000000.0, 6) AS raw_out
                    FROM product_ai_usages u
                    JOIN product_ai_models m ON m.id = u.product_ai_model_id
                    WHERE u.cost > 0
                ),
                alloc AS (
                    SELECT
                        id,
                        cost,
                        CASE
                            WHEN (raw_in + raw_cached + raw_out) > 0 THEN LEAST(cost, ROUND(cost * raw_in / (raw_in + raw_cached + raw_out), 6))
                            WHEN (input_tokens + cached_input_tokens + output_tokens) > 0 THEN LEAST(cost, ROUND(cost * input_tokens::numeric / (input_tokens + cached_input_tokens + output_tokens), 6))
                            ELSE cost
                        END AS step_in,
                        CASE
                            WHEN (raw_in + raw_cached + raw_out) > 0 THEN ROUND(cost * raw_cached / (raw_in + raw_cached + raw_out), 6)
                            WHEN (input_tokens + cached_input_tokens + output_tokens) > 0 THEN ROUND(cost * cached_input_tokens::numeric / (input_tokens + cached_input_tokens + output_tokens), 6)
                            ELSE 0::numeric(19,6)
                        END AS step_cached
                    FROM calc
                )
                UPDATE product_ai_usages u
                SET
                    input_cost = a.step_in,
                    cached_input_cost = LEAST(a.cost - a.step_in, a.step_cached),
                    output_cost = GREATEST(0::numeric(19,6), a.cost - a.step_in - LEAST(a.cost - a.step_in, a.step_cached))
                FROM alloc a
                WHERE u.id = a.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_product_ai_usages_tier_costs",
                table: "product_ai_usages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_product_ai_models_cached_input_price",
                table: "product_ai_models");

            migrationBuilder.DropColumn(
                name: "cached_input_cost",
                table: "product_ai_usages");

            migrationBuilder.DropColumn(
                name: "input_cost",
                table: "product_ai_usages");

            migrationBuilder.DropColumn(
                name: "output_cost",
                table: "product_ai_usages");

            migrationBuilder.DropColumn(
                name: "cached_input_price_per_million",
                table: "product_ai_models");
        }
    }
}

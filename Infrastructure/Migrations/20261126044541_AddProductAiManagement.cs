using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductAiManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "product_ai_models",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    provider = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    model_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    external_key = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    input_price_per_million = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    output_price_per_million = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "USD"),
                    extra_settings = table.Column<JsonElement>(type: "jsonb", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_ai_models", x => x.id);
                    table.CheckConstraint("ck_product_ai_models_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_product_ai_models_external_key", "external_key IS NULL OR external_key ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_product_ai_models_input_price", "input_price_per_million IS NULL OR (input_price_per_million >= 0 AND input_price_per_million <> 'NaN'::numeric)");
                    table.CheckConstraint("ck_product_ai_models_output_price", "output_price_per_million IS NULL OR (output_price_per_million >= 0 AND output_price_per_million <> 'NaN'::numeric)");
                    table.CheckConstraint("ck_product_ai_models_required_text", "name ~ '[^[:space:]]' AND provider ~ '[^[:space:]]' AND model_name ~ '[^[:space:]]' AND status ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_product_ai_models_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "product_ai_usages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_ai_model_id = table.Column<long>(type: "bigint", nullable: false),
                    usage_date = table.Column<DateOnly>(type: "date", nullable: false),
                    task_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    request_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    error_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    input_tokens = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    cached_input_tokens = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    output_tokens = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    cost = table.Column<decimal>(type: "numeric(19,6)", precision: 19, scale: 6, nullable: false, defaultValue: 0m),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "USD"),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_ai_usages", x => x.id);
                    table.CheckConstraint("ck_product_ai_usages_cost", "cost >= 0 AND cost <> 'NaN'::numeric");
                    table.CheckConstraint("ck_product_ai_usages_counts", "request_count >= 0 AND error_count >= 0");
                    table.CheckConstraint("ck_product_ai_usages_currency", "currency ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_product_ai_usages_task_name", "task_name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_product_ai_usages_tokens", "input_tokens >= 0 AND cached_input_tokens >= 0 AND output_tokens >= 0");
                    table.ForeignKey(
                        name: "fk_product_ai_usages_product_ai_models_product_ai_model_id",
                        column: x => x.product_ai_model_id,
                        principalTable: "product_ai_models",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_product_ai_models_external_key",
                table: "product_ai_models",
                column: "external_key",
                unique: true,
                filter: "external_key IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_product_ai_models_product_id_provider_model_name",
                table: "product_ai_models",
                columns: new[] { "product_id", "provider", "model_name" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_product_ai_models_product_id_status",
                table: "product_ai_models",
                columns: new[] { "product_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_product_ai_usages_product_ai_model_id_usage_date_task_name",
                table: "product_ai_usages",
                columns: new[] { "product_ai_model_id", "usage_date", "task_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_ai_usages_usage_date",
                table: "product_ai_usages",
                column: "usage_date");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_ai_usages");

            migrationBuilder.DropTable(
                name: "product_ai_models");
        }
    }
}

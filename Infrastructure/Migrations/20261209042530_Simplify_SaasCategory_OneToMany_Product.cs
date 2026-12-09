using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Simplify_SaasCategory_OneToMany_Product : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions");

            migrationBuilder.AddColumn<long>(
                name: "product_id",
                table: "saas_categories",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            // Backfill saas_categories.product_id before dropping saas_category_products and adding FKs.
            migrationBuilder.Sql("""
                -- 1. Prefer existing product link from saas_category_products
                UPDATE saas_categories c
                SET product_id = sub.product_id
                FROM (
                    SELECT DISTINCT ON (saas_category_id) saas_category_id, product_id
                    FROM saas_category_products
                    ORDER BY saas_category_id, product_id
                ) sub
                WHERE c.id = sub.saas_category_id
                  AND c.product_id = 0;

                -- 2. Fallback to product_id referenced by existing saas_subscriptions
                UPDATE saas_categories c
                SET product_id = sub.product_id
                FROM (
                    SELECT DISTINCT ON (saas_category_id) saas_category_id, product_id
                    FROM saas_subscriptions
                    WHERE saas_category_id IS NOT NULL AND product_id IS NOT NULL
                    ORDER BY saas_category_id, id
                ) sub
                WHERE c.id = sub.saas_category_id
                  AND c.product_id = 0;

                -- 3. Fallback to first available product for remaining unlinked categories
                UPDATE saas_categories c
                SET product_id = p.id
                FROM (
                    SELECT id
                    FROM products
                    ORDER BY deleted_at NULLS FIRST, id
                    LIMIT 1
                ) p
                WHERE c.product_id = 0;

                -- 4. If products table is completely empty, unlink subscriptions and remove orphan categories
                UPDATE saas_subscriptions s
                SET saas_category_id = NULL
                WHERE s.saas_category_id IN (SELECT id FROM saas_categories WHERE product_id = 0);

                DELETE FROM saas_categories
                WHERE product_id = 0;

                -- 5. Ensure existing saas_subscriptions satisfy composite FK (saas_category_id, product_id)
                UPDATE saas_subscriptions s
                SET product_id = c.product_id
                FROM saas_categories c
                WHERE s.saas_category_id = c.id
                  AND s.product_id IS NULL;

                UPDATE saas_subscriptions s
                SET saas_category_id = NULL
                FROM saas_categories c
                WHERE s.saas_category_id = c.id
                  AND s.product_id IS NOT NULL
                  AND s.product_id <> c.product_id;
                """);

            migrationBuilder.DropTable(
                name: "saas_category_products");

            migrationBuilder.AddUniqueConstraint(
                name: "ak_saas_categories_id_product_id",
                table: "saas_categories",
                columns: new[] { "id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "ix_saas_subscriptions_saas_category_id_product_id",
                table: "saas_subscriptions",
                columns: new[] { "saas_category_id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "ix_saas_categories_product_id",
                table: "saas_categories",
                column: "product_id");

            migrationBuilder.AddForeignKey(
                name: "fk_saas_categories_products_product_id",
                table: "saas_categories",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id_product",
                table: "saas_subscriptions",
                columns: new[] { "saas_category_id", "product_id" },
                principalTable: "saas_categories",
                principalColumns: new[] { "id", "product_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_saas_categories_products_product_id",
                table: "saas_categories");

            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id_product",
                table: "saas_subscriptions");

            migrationBuilder.DropIndex(
                name: "ix_saas_subscriptions_saas_category_id_product_id",
                table: "saas_subscriptions");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_saas_categories_id_product_id",
                table: "saas_categories");

            migrationBuilder.DropIndex(
                name: "ix_saas_categories_product_id",
                table: "saas_categories");

            migrationBuilder.DropColumn(
                name: "product_id",
                table: "saas_categories");

            migrationBuilder.CreateTable(
                name: "saas_category_products",
                columns: table => new
                {
                    saas_category_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    revenue_share_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_saas_category_products", x => new { x.saas_category_id, x.product_id });
                    table.CheckConstraint("ck_saas_category_products_revenue_share_percent", "revenue_share_percent > 0 AND revenue_share_percent <= 100 AND revenue_share_percent <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_saas_category_products_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_saas_category_products_saas_categories_saas_category_id",
                        column: x => x.saas_category_id,
                        principalTable: "saas_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_saas_category_products_product_id",
                table: "saas_category_products",
                column: "product_id");

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions",
                column: "saas_category_id",
                principalTable: "saas_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

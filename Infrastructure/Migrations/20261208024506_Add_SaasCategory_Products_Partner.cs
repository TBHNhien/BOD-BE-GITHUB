using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_SaasCategory_Products_Partner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_products_product_id",
                table: "saas_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions");

            migrationBuilder.AddColumn<long>(
                name: "partner_id",
                table: "saas_subscriptions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "saas_category_products",
                columns: table => new
                {
                    saas_category_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    revenue_share_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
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
                name: "ix_saas_subscriptions_partner_id",
                table: "saas_subscriptions",
                column: "partner_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_category_products_product_id",
                table: "saas_category_products",
                column: "product_id");

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_partners_partner_id",
                table: "saas_subscriptions",
                column: "partner_id",
                principalTable: "partners",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_products_product_id",
                table: "saas_subscriptions",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions",
                column: "saas_category_id",
                principalTable: "saas_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_partners_partner_id",
                table: "saas_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_products_product_id",
                table: "saas_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions");

            migrationBuilder.DropTable(
                name: "saas_category_products");

            migrationBuilder.DropIndex(
                name: "ix_saas_subscriptions_partner_id",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "partner_id",
                table: "saas_subscriptions");

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_products_product_id",
                table: "saas_subscriptions",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions",
                column: "saas_category_id",
                principalTable: "saas_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_Saas_Category_Pricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "list_price",
                table: "saas_subscriptions",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "billing_cycle",
                table: "saas_categories",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "MONTHLY");

            migrationBuilder.AddColumn<decimal>(
                name: "price",
                table: "saas_categories",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_list_price",
                table: "saas_subscriptions",
                sql: "list_price >= 0 AND list_price <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_categories_billing_cycle",
                table: "saas_categories",
                sql: "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_categories_price",
                table: "saas_categories",
                sql: "price >= 0 AND price <> 'NaN'::numeric");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_list_price",
                table: "saas_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_categories_billing_cycle",
                table: "saas_categories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_categories_price",
                table: "saas_categories");

            migrationBuilder.DropColumn(
                name: "list_price",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "billing_cycle",
                table: "saas_categories");

            migrationBuilder.DropColumn(
                name: "price",
                table: "saas_categories");
        }
    }
}

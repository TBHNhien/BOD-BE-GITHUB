using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDealCommissionAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "commission_amount",
                table: "saas_subscriptions",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "commission_amount",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_commission_amount",
                table: "saas_subscriptions",
                sql: "commission_amount >= 0 AND commission_amount <> 'NaN'::numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_commission_amount",
                table: "projects",
                sql: "commission_amount >= 0 AND commission_amount <> 'NaN'::numeric");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_commission_amount",
                table: "saas_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_commission_amount",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "commission_amount",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "commission_amount",
                table: "projects");
        }
    }
}

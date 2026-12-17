using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_AccountCount_SaaS : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "account_count",
                table: "saas_subscriptions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_account_count",
                table: "saas_subscriptions",
                sql: "account_count IS NULL OR account_count >= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_account_count",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "account_count",
                table: "saas_subscriptions");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_BillingCycle_ExpandStatus_SaasSubscription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "saas_subscriptions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AddColumn<string>(
                name: "billing_cycle",
                table: "saas_subscriptions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_billing_cycle",
                table: "saas_subscriptions",
                sql: "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_saas_subscriptions_status",
                table: "saas_subscriptions",
                sql: "status IN ('NEW','ACTIVE','RENEWED','INACTIVE','CANCELED')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_billing_cycle",
                table: "saas_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_saas_subscriptions_status",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "billing_cycle",
                table: "saas_subscriptions");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "saas_subscriptions",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);
        }
    }
}

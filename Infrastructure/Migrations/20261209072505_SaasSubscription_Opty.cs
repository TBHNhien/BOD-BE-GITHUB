using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SaasSubscription_Opty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "need_description",
                table: "crm_opportunities",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "saas_subscription_id",
                table: "crm_opportunities",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_need_description",
                table: "crm_opportunities",
                column: "need_description");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_saas_subscription_id",
                table: "crm_opportunities",
                column: "saas_subscription_id",
                unique: true,
                filter: "saas_subscription_id IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_crm_opportunities_saas_subscriptions_saas_subscription_id",
                table: "crm_opportunities",
                column: "saas_subscription_id",
                principalTable: "saas_subscriptions",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_crm_opportunities_saas_subscriptions_saas_subscription_id",
                table: "crm_opportunities");

            migrationBuilder.DropIndex(
                name: "ix_crm_opportunities_need_description",
                table: "crm_opportunities");

            migrationBuilder.DropIndex(
                name: "ix_crm_opportunities_saas_subscription_id",
                table: "crm_opportunities");

            migrationBuilder.DropColumn(
                name: "need_description",
                table: "crm_opportunities");

            migrationBuilder.DropColumn(
                name: "saas_subscription_id",
                table: "crm_opportunities");
        }
    }
}

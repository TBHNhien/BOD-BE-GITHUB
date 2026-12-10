using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectToSaasSubscription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "project_id",
                table: "saas_subscriptions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_saas_subscriptions_project_id",
                table: "saas_subscriptions",
                column: "project_id");

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_projects_project_id",
                table: "saas_subscriptions",
                column: "project_id",
                principalTable: "projects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_projects_project_id",
                table: "saas_subscriptions");

            migrationBuilder.DropIndex(
                name: "ix_saas_subscriptions_project_id",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "project_id",
                table: "saas_subscriptions");
        }
    }
}

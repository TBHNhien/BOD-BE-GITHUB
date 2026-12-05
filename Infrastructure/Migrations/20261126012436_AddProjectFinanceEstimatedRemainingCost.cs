using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectFinanceEstimatedRemainingCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "forecast_pn_l",
                table: "project_finances",
                type: "numeric(20,2)",
                precision: 20,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(19,2)",
                oldPrecision: 19,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "estimated_remaining_cost",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_project_finances_estimated_remaining_cost",
                table: "project_finances",
                sql: "estimated_remaining_cost >= 0 AND estimated_remaining_cost <> 'NaN'::numeric");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_project_finances_estimated_remaining_cost",
                table: "project_finances");

            migrationBuilder.DropColumn(
                name: "estimated_remaining_cost",
                table: "project_finances");

            migrationBuilder.AlterColumn<decimal>(
                name: "forecast_pn_l",
                table: "project_finances",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(20,2)",
                oldPrecision: 20,
                oldScale: 2,
                oldNullable: true);
        }
    }
}

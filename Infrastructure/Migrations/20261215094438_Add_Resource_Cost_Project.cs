using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_Resource_Cost_Project : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "resource_ba_cost",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "resource_dev_cost",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "resource_implementation_cost",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "resource_pmo_cost",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "resource_qa_cost",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "resource_support_ops_cost",
                table: "projects",
                type: "numeric(19,2)",
                precision: 19,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_projects_resource_costs",
                table: "projects",
                sql: "(resource_dev_cost IS NULL OR (resource_dev_cost >= 0 AND resource_dev_cost <> 'NaN'::numeric)) AND (resource_ba_cost IS NULL OR (resource_ba_cost >= 0 AND resource_ba_cost <> 'NaN'::numeric)) AND (resource_qa_cost IS NULL OR (resource_qa_cost >= 0 AND resource_qa_cost <> 'NaN'::numeric)) AND (resource_implementation_cost IS NULL OR (resource_implementation_cost >= 0 AND resource_implementation_cost <> 'NaN'::numeric)) AND (resource_support_ops_cost IS NULL OR (resource_support_ops_cost >= 0 AND resource_support_ops_cost <> 'NaN'::numeric)) AND (resource_pmo_cost IS NULL OR (resource_pmo_cost >= 0 AND resource_pmo_cost <> 'NaN'::numeric))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_projects_resource_costs",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_ba_cost",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_dev_cost",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_implementation_cost",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_pmo_cost",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_qa_cost",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "resource_support_ops_cost",
                table: "projects");
        }
    }
}

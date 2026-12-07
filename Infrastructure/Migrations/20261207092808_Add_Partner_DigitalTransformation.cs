using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_Partner_DigitalTransformation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_digital_transformation_revenues_vietnam_provinces_province_",
                table: "digital_transformation_revenues");

            migrationBuilder.AddColumn<bool>(
                name: "is_digital_transformation",
                table: "partners",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "province_id",
                table: "partners",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_partners_dt_province_id",
                table: "partners",
                column: "province_id",
                unique: true,
                filter: "is_digital_transformation = true AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_partners_is_digital_transformation",
                table: "partners",
                column: "is_digital_transformation");

            migrationBuilder.AddCheckConstraint(
                name: "ck_partners_dt_province",
                table: "partners",
                sql: "NOT is_digital_transformation OR province_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_partners_vietnam_provinces_province_id",
                table: "partners",
                column: "province_id",
                principalTable: "vietnam_provinces",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_partners_vietnam_provinces_province_id",
                table: "partners");

            migrationBuilder.DropIndex(
                name: "ix_partners_dt_province_id",
                table: "partners");

            migrationBuilder.DropIndex(
                name: "ix_partners_is_digital_transformation",
                table: "partners");

            migrationBuilder.DropCheckConstraint(
                name: "ck_partners_dt_province",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "is_digital_transformation",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "province_id",
                table: "partners");

            migrationBuilder.AddForeignKey(
                name: "fk_digital_transformation_revenues_vietnam_provinces_province_",
                table: "digital_transformation_revenues",
                column: "province_id",
                principalTable: "vietnam_provinces",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

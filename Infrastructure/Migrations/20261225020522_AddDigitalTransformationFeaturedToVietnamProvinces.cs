using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDigitalTransformationFeaturedToVietnamProvinces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_digital_transformation_featured",
                table: "vietnam_provinces",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE vietnam_provinces
                SET is_digital_transformation_featured = TRUE
                WHERE code IN ('15', '44', '24', '17', '19', '40', '23', '28', '21', '25', '30', '12');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_digital_transformation_featured",
                table: "vietnam_provinces");
        }
    }
}

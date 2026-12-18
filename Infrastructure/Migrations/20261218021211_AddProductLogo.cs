using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductLogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "logo_file_id",
                table: "products",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_logo_file_id",
                table: "products",
                column: "logo_file_id");

            migrationBuilder.AddForeignKey(
                name: "fk_products_file_attachments_logo_file_id",
                table: "products",
                column: "logo_file_id",
                principalTable: "file_attachments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_products_file_attachments_logo_file_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_logo_file_id",
                table: "products");

            migrationBuilder.DropColumn(
                name: "logo_file_id",
                table: "products");
        }
    }
}

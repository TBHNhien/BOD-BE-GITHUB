using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectAndPartnerLogoFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "logo_file_id",
                table: "projects",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "logo_file_id",
                table: "partners",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_projects_logo_file_id",
                table: "projects",
                column: "logo_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_partners_logo_file_id",
                table: "partners",
                column: "logo_file_id");

            migrationBuilder.AddForeignKey(
                name: "fk_partners_file_attachments_logo_file_id",
                table: "partners",
                column: "logo_file_id",
                principalTable: "file_attachments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_projects_file_attachments_logo_file_id",
                table: "projects",
                column: "logo_file_id",
                principalTable: "file_attachments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_partners_file_attachments_logo_file_id",
                table: "partners");

            migrationBuilder.DropForeignKey(
                name: "fk_projects_file_attachments_logo_file_id",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_projects_logo_file_id",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "ix_partners_logo_file_id",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "logo_file_id",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "logo_file_id",
                table: "partners");
        }
    }
}

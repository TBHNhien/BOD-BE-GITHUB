using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "language",
                table: "document_folders",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "NONE");

            migrationBuilder.AddColumn<string>(
                name: "language",
                table: "company_documents",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "NONE");

            migrationBuilder.AddCheckConstraint(
                name: "ck_document_folders_language",
                table: "document_folders",
                sql: "language IN ('NONE','VI','EN','ZH')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_company_documents_language",
                table: "company_documents",
                sql: "language IN ('NONE','VI','EN','ZH')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_document_folders_language",
                table: "document_folders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_company_documents_language",
                table: "company_documents");

            migrationBuilder.DropColumn(
                name: "language",
                table: "document_folders");

            migrationBuilder.DropColumn(
                name: "language",
                table: "company_documents");
        }
    }
}

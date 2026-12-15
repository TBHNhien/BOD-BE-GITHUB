using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingDocumentParentChild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "parent_document_id",
                table: "accounting_documents",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounting_documents_parent_document_id",
                table: "accounting_documents",
                column: "parent_document_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_accounting_documents_no_self_parent",
                table: "accounting_documents",
                sql: "parent_document_id IS NULL OR parent_document_id <> id");

            migrationBuilder.AddForeignKey(
                name: "fk_accounting_documents_accounting_documents_parent_document_id",
                table: "accounting_documents",
                column: "parent_document_id",
                principalTable: "accounting_documents",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_accounting_documents_accounting_documents_parent_document_id",
                table: "accounting_documents");

            migrationBuilder.DropIndex(
                name: "ix_accounting_documents_parent_document_id",
                table: "accounting_documents");

            migrationBuilder.DropCheckConstraint(
                name: "ck_accounting_documents_no_self_parent",
                table: "accounting_documents");

            migrationBuilder.DropColumn(
                name: "parent_document_id",
                table: "accounting_documents");
        }
    }
}

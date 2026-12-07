using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.CreateTable(
                name: "accounting_document_categories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounting_document_categories", x => x.id);
                    table.CheckConstraint("ck_accounting_document_categories_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_accounting_document_categories_sort_order", "sort_order >= 0");
                });

            // Seed default categories once in this migration; startup will not recreate deleted categories.
            migrationBuilder.Sql("""
                INSERT INTO accounting_document_categories (id, code, name, sort_order, is_active, created_at)
                VALUES
                    (1, 'BCTC', 'Báo cáo tài chính (BCTC)', 10, TRUE, CURRENT_TIMESTAMP),
                    (2, 'BHXH', 'Bảo hiểm xã hội (BHXH)', 20, TRUE, CURRENT_TIMESTAMP),
                    (3, 'TAX', 'Thuế', 30, TRUE, CURRENT_TIMESTAMP);
                SELECT setval(pg_get_serial_sequence('accounting_document_categories', 'id'), 3, true);
                """);

            migrationBuilder.CreateTable(
                name: "accounting_documents",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    period_label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    document_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "RECONCILING"),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounting_documents", x => x.id);
                    table.CheckConstraint("ck_accounting_documents_title", "title ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_accounting_documents_year", "year >= 2000 AND year <= 2100");
                    table.ForeignKey(
                        name: "fk_accounting_documents_accounting_document_categories_categor",
                        column: x => x.category_id,
                        principalTable: "accounting_document_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_accounting_documents_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND storage_type = 'AccountingPrivate')");

            migrationBuilder.CreateIndex(
                name: "ix_accounting_document_categories_code",
                table: "accounting_document_categories",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounting_documents_category_id",
                table: "accounting_documents",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_accounting_documents_file_attachment_id",
                table: "accounting_documents",
                column: "file_attachment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounting_documents_year_category_id_document_date",
                table: "accounting_documents",
                columns: new[] { "year", "category_id", "document_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accounting_documents");

            migrationBuilder.DropTable(
                name: "accounting_document_categories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND storage_type = 'ProjectPrivate')");
        }
    }
}

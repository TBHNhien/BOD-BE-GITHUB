using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.AddColumn<long>(
                name: "owner_product_id",
                table: "file_attachments",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "product_document_upload_batches",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payload_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    file_ids = table.Column<long[]>(type: "bigint[]", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_document_upload_batches", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_document_upload_batches_asp_net_users_created_by_user",
                        column: x => x.created_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_document_upload_batches_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "product_documents",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    display_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    document_date = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    allow_ai_read = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_documents", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_documents_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_product_documents_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_file_attachments_owner_product_id_id",
                table: "file_attachments",
                columns: new[] { "owner_product_id", "id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL AND owner_product_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND owner_product_id IS NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'AccountingPrivate') OR (access_scope = 'DOCUMENT_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'DocumentPrivate') OR (access_scope = 'PRODUCT_PRIVATE' AND owner_product_id IS NOT NULL AND owner_project_id IS NULL AND storage_type = 'ProductPrivate')");

            migrationBuilder.CreateIndex(
                name: "ix_product_document_upload_batches_created_by_user_id",
                table: "product_document_upload_batches",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_document_upload_batches_product_id_operation_id",
                table: "product_document_upload_batches",
                columns: new[] { "product_id", "operation_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_documents_file_attachment_id",
                table: "product_documents",
                column: "file_attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_documents_product_id_file_attachment_id",
                table: "product_documents",
                columns: new[] { "product_id", "file_attachment_id" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_product_documents_product_id_type",
                table: "product_documents",
                columns: new[] { "product_id", "type" });

            migrationBuilder.AddForeignKey(
                name: "fk_file_attachments_products_owner_product_id",
                table: "file_attachments",
                column: "owner_product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_file_attachments_products_owner_product_id",
                table: "file_attachments");

            migrationBuilder.DropTable(
                name: "product_document_upload_batches");

            migrationBuilder.DropTable(
                name: "product_documents");

            migrationBuilder.DropIndex(
                name: "ix_file_attachments_owner_product_id_id",
                table: "file_attachments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.DropColumn(
                name: "owner_product_id",
                table: "file_attachments");

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND storage_type = 'AccountingPrivate') OR (access_scope = 'DOCUMENT_PRIVATE' AND owner_project_id IS NULL AND storage_type = 'DocumentPrivate')");
        }
    }
}

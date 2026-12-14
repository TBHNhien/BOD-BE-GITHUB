using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_Document_Table : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.CreateTable(
                name: "document_folders",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    parent_id = table.Column<long>(type: "bigint", nullable: true),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    access_level = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "ALL"),
                    source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "MANUAL"),
                    external_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    external_web_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    last_synced_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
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
                    table.PrimaryKey("pk_document_folders", x => x.id);
                    table.CheckConstraint("ck_document_folders_access_level", "access_level IN ('ALL','MANAGER','ADMIN','SUPER_ADMIN')");
                    table.CheckConstraint("ck_document_folders_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_document_folders_no_self_parent", "parent_id IS NULL OR parent_id <> id");
                    table.CheckConstraint("ck_document_folders_sort_order", "sort_order >= 0");
                    table.CheckConstraint("ck_document_folders_source", "source IN ('MANUAL','SHAREPOINT')");
                    table.ForeignKey(
                        name: "fk_document_folders_document_folders_parent_id",
                        column: x => x.parent_id,
                        principalTable: "document_folders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_sync_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    trigger_source = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "MANUAL"),
                    triggered_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "RUNNING"),
                    folders_created = table.Column<int>(type: "integer", nullable: false),
                    folders_updated = table.Column<int>(type: "integer", nullable: false),
                    folders_deleted = table.Column<int>(type: "integer", nullable: false),
                    documents_created = table.Column<int>(type: "integer", nullable: false),
                    documents_updated = table.Column<int>(type: "integer", nullable: false),
                    documents_skipped = table.Column<int>(type: "integer", nullable: false),
                    documents_deleted = table.Column<int>(type: "integer", nullable: false),
                    error_message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_sync_logs", x => x.id);
                    table.CheckConstraint("ck_document_sync_logs_status", "status IN ('RUNNING','SUCCESS','FAILED')");
                });

            migrationBuilder.CreateTable(
                name: "company_documents",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    folder_id = table.Column<long>(type: "bigint", nullable: false),
                    title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "MANUAL"),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: true),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    file_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    content_type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    file_size = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    access_level = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "ALL"),
                    allow_ai_read = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    external_drive_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    external_item_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    external_e_tag = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    external_web_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    external_last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_synced_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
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
                    table.PrimaryKey("pk_company_documents", x => x.id);
                    table.CheckConstraint("ck_company_documents_access_level", "access_level IN ('ALL','MANAGER','ADMIN','SUPER_ADMIN')");
                    table.CheckConstraint("ck_company_documents_file_name", "file_name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_company_documents_file_size", "file_size >= 0");
                    table.CheckConstraint("ck_company_documents_file_type", "file_type ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_company_documents_sort_order", "sort_order >= 0");
                    table.CheckConstraint("ck_company_documents_source", "source IN ('MANUAL','SHAREPOINT')");
                    table.CheckConstraint("ck_company_documents_source_ref", "(source = 'MANUAL' AND file_attachment_id IS NOT NULL) OR (source = 'SHAREPOINT' AND external_drive_id IS NOT NULL AND external_item_id IS NOT NULL)");
                    table.CheckConstraint("ck_company_documents_title", "title ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_company_documents_document_folders_folder_id",
                        column: x => x.folder_id,
                        principalTable: "document_folders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_company_documents_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND storage_type = 'AccountingPrivate') OR (access_scope = 'DOCUMENT_PRIVATE' AND owner_project_id IS NULL AND storage_type = 'DocumentPrivate')");

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_allow_ai_read_access_level",
                table: "company_documents",
                columns: new[] { "allow_ai_read", "access_level" });

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_external_item_id",
                table: "company_documents",
                column: "external_item_id",
                unique: true,
                filter: "external_item_id IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_file_attachment_id",
                table: "company_documents",
                column: "file_attachment_id",
                unique: true,
                filter: "file_attachment_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_file_type",
                table: "company_documents",
                column: "file_type");

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_folder_id",
                table: "company_documents",
                column: "folder_id");

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_is_active_sort_order_id",
                table: "company_documents",
                columns: new[] { "is_active", "sort_order", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_company_documents_source",
                table: "company_documents",
                column: "source");

            migrationBuilder.CreateIndex(
                name: "ix_document_folders_access_level",
                table: "document_folders",
                column: "access_level");

            migrationBuilder.CreateIndex(
                name: "ix_document_folders_code",
                table: "document_folders",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_document_folders_external_id",
                table: "document_folders",
                column: "external_id",
                unique: true,
                filter: "external_id IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_document_folders_is_active_sort_order_name",
                table: "document_folders",
                columns: new[] { "is_active", "sort_order", "name" });

            migrationBuilder.CreateIndex(
                name: "ix_document_folders_parent_id",
                table: "document_folders",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_document_folders_source",
                table: "document_folders",
                column: "source");

            migrationBuilder.CreateIndex(
                name: "ix_document_sync_logs_started_at",
                table: "document_sync_logs",
                column: "started_at");

            migrationBuilder.CreateIndex(
                name: "ix_document_sync_logs_status",
                table: "document_sync_logs",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "company_documents");

            migrationBuilder.DropTable(
                name: "document_sync_logs");

            migrationBuilder.DropTable(
                name: "document_folders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND storage_type = 'AccountingPrivate')");
        }
    }
}

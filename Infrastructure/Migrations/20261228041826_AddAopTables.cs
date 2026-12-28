using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAopTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.CreateTable(
                name: "aop_document_upload_batches",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payload_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    file_ids = table.Column<long[]>(type: "bigint[]", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_aop_document_upload_batches", x => x.id);
                    table.CheckConstraint("ck_aop_document_upload_batches_company_code", "company_code ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_aop_document_upload_batches_month", "month >= 1 AND month <= 12");
                    table.CheckConstraint("ck_aop_document_upload_batches_year", "year >= 2020 AND year <= 2100");
                });

            migrationBuilder.CreateTable(
                name: "aop_plans",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    currency = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "VND"),
                    version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_aop_plans", x => x.id);
                    table.CheckConstraint("ck_aop_plans_company_code", "company_code ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_aop_plans_year", "year >= 2020 AND year <= 2100");
                });

            migrationBuilder.CreateTable(
                name: "aop_plan_documents",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_id = table.Column<long>(type: "bigint", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    group = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    file_attachment_id = table.Column<long>(type: "bigint", nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_aop_plan_documents", x => x.id);
                    table.CheckConstraint("ck_aop_plan_documents_month", "month >= 1 AND month <= 12");
                    table.ForeignKey(
                        name: "fk_aop_plan_documents_aop_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "aop_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_aop_plan_documents_file_attachments_file_attachment_id",
                        column: x => x.file_attachment_id,
                        principalTable: "file_attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "aop_plan_months",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_id = table.Column<long>(type: "bigint", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_aop_plan_months", x => x.id);
                    table.CheckConstraint("ck_aop_plan_months_month", "month >= 1 AND month <= 12");
                    table.ForeignKey(
                        name: "fk_aop_plan_months_aop_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "aop_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "aop_plan_expenses",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_month_id = table.Column<long>(type: "bigint", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    amount_vnd = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_aop_plan_expenses", x => x.id);
                    table.CheckConstraint("ck_aop_plan_expenses_amount", "amount_vnd IS NULL OR amount_vnd >= 0");
                    table.ForeignKey(
                        name: "fk_aop_plan_expenses_aop_plan_months_plan_month_id",
                        column: x => x.plan_month_id,
                        principalTable: "aop_plan_months",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_aop_plan_expenses_company_expense_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "company_expense_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "aop_plan_revenues",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_month_id = table.Column<long>(type: "bigint", nullable: false),
                    source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    amount_vnd = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_aop_plan_revenues", x => x.id);
                    table.CheckConstraint("ck_aop_plan_revenues_amount", "amount_vnd IS NULL OR amount_vnd >= 0");
                    table.ForeignKey(
                        name: "fk_aop_plan_revenues_aop_plan_months_plan_month_id",
                        column: x => x.plan_month_id,
                        principalTable: "aop_plan_months",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL AND owner_product_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND owner_product_id IS NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'AccountingPrivate') OR (access_scope = 'DOCUMENT_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'DocumentPrivate') OR (access_scope = 'PRODUCT_PRIVATE' AND owner_product_id IS NOT NULL AND owner_project_id IS NULL AND storage_type = 'ProductPrivate') OR (access_scope = 'AOP_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'AopPrivate')");

            migrationBuilder.CreateIndex(
                name: "ix_aop_document_upload_batches_scope_operation_id",
                table: "aop_document_upload_batches",
                columns: new[] { "company_code", "year", "month", "operation_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_aop_plan_documents_file_attachment_id",
                table: "aop_plan_documents",
                column: "file_attachment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_aop_plan_documents_plan_id_month",
                table: "aop_plan_documents",
                columns: new[] { "plan_id", "month" });

            migrationBuilder.CreateIndex(
                name: "ix_aop_plan_expenses_category_id",
                table: "aop_plan_expenses",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_aop_plan_expenses_plan_month_id_category_id",
                table: "aop_plan_expenses",
                columns: new[] { "plan_month_id", "category_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_aop_plan_months_plan_id_month",
                table: "aop_plan_months",
                columns: new[] { "plan_id", "month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_aop_plan_revenues_plan_month_id_source",
                table: "aop_plan_revenues",
                columns: new[] { "plan_month_id", "source" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_aop_plans_company_code_year",
                table: "aop_plans",
                columns: new[] { "company_code", "year" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "aop_document_upload_batches");

            migrationBuilder.DropTable(
                name: "aop_plan_documents");

            migrationBuilder.DropTable(
                name: "aop_plan_expenses");

            migrationBuilder.DropTable(
                name: "aop_plan_revenues");

            migrationBuilder.DropTable(
                name: "aop_plan_months");

            migrationBuilder.DropTable(
                name: "aop_plans");

            migrationBuilder.DropCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments");

            migrationBuilder.AddCheckConstraint(
                name: "ck_file_attachments_scope",
                table: "file_attachments",
                sql: "(access_scope = 'SHARED' AND owner_project_id IS NULL AND owner_product_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND owner_product_id IS NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'AccountingPrivate') OR (access_scope = 'DOCUMENT_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'DocumentPrivate') OR (access_scope = 'PRODUCT_PRIVATE' AND owner_product_id IS NOT NULL AND owner_project_id IS NULL AND storage_type = 'ProductPrivate')");
        }
    }
}

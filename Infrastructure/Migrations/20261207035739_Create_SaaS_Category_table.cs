using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Create_SaaS_Category_table : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "plan_tier",
                table: "saas_subscriptions",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12);

            migrationBuilder.AddColumn<long>(
                name: "saas_category_id",
                table: "saas_subscriptions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "saas_categories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("pk_saas_categories", x => x.id);
                    table.CheckConstraint("ck_saas_categories_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_saas_categories_sort_order", "sort_order >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "ix_saas_subscriptions_saas_category_id",
                table: "saas_subscriptions",
                column: "saas_category_id");

            migrationBuilder.CreateIndex(
                name: "ix_saas_categories_code",
                table: "saas_categories",
                column: "code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions",
                column: "saas_category_id",
                principalTable: "saas_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_saas_subscriptions_saas_categories_saas_category_id",
                table: "saas_subscriptions");

            migrationBuilder.DropTable(
                name: "saas_categories");

            migrationBuilder.DropIndex(
                name: "ix_saas_subscriptions_saas_category_id",
                table: "saas_subscriptions");

            migrationBuilder.DropColumn(
                name: "saas_category_id",
                table: "saas_subscriptions");

            migrationBuilder.AlterColumn<string>(
                name: "plan_tier",
                table: "saas_subscriptions",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12,
                oldNullable: true);
        }
    }
}

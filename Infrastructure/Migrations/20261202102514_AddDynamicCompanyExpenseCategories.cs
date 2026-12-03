using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDynamicCompanyExpenseCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_company_expenses_period_type_period_start_category",
                table: "company_expenses");

            migrationBuilder.DropCheckConstraint(
                name: "ck_company_expenses_category",
                table: "company_expenses");

            migrationBuilder.DropCheckConstraint(
                name: "ck_company_expenses_other_notes",
                table: "company_expenses");

            migrationBuilder.AddColumn<long>(
                name: "category_id",
                table: "company_expenses",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "company_expense_categories",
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
                    table.PrimaryKey("pk_company_expense_categories", x => x.id);
                    table.CheckConstraint("ck_company_expense_categories_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_company_expense_categories_sort_order", "sort_order >= 0");
                });

            // Seed once in this migration; startup must not recreate deleted categories.
            migrationBuilder.Sql("""
                INSERT INTO company_expense_categories (id, code, name, sort_order, is_active, created_at)
                VALUES
                    (1, 'PERSONNEL', 'Nhân sự', 10, TRUE, CURRENT_TIMESTAMP),
                    (2, 'INFRASTRUCTURE_CLOUD', 'Hạ tầng & Cloud', 20, TRUE, CURRENT_TIMESTAMP),
                    (3, 'EQUIPMENT_IOT', 'Thiết bị & IoT', 30, TRUE, CURRENT_TIMESTAMP),
                    (4, 'OPERATIONS', 'Vận hành', 40, TRUE, CURRENT_TIMESTAMP),
                    (5, 'OTHER', 'Khác', 50, TRUE, CURRENT_TIMESTAMP);
                SELECT setval(pg_get_serial_sequence('company_expense_categories', 'id'), 5, true);

                -- Include soft-deleted expenses and leave all amounts and audit fields unchanged.
                UPDATE company_expenses AS expense
                SET category_id = category.id
                FROM company_expense_categories AS category
                WHERE expense.category = category.code;
                """);

            migrationBuilder.AlterColumn<long>(
                name: "category_id", table: "company_expenses", type: "bigint", nullable: false,
                oldClrType: typeof(long), oldType: "bigint", oldNullable: true);
            migrationBuilder.DropColumn(name: "category", table: "company_expenses");

            // A check constraint cannot look up the category code through the foreign key.
            migrationBuilder.Sql("""
                CREATE FUNCTION validate_company_expense_other_notes() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW.amount > 0 AND COALESCE(NEW.notes, '') !~ '[^[:space:]]'
                       AND EXISTS (SELECT 1 FROM company_expense_categories WHERE id = NEW.category_id AND code = 'OTHER')
                    THEN
                        RAISE EXCEPTION 'Notes are required for a positive amount in the OTHER category.'
                            USING ERRCODE = '23514', CONSTRAINT = 'ck_company_expenses_other_notes';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER company_expenses_other_notes
                    BEFORE INSERT OR UPDATE OF category_id, amount, notes ON company_expenses
                    FOR EACH ROW EXECUTE FUNCTION validate_company_expense_other_notes();
                """);

            migrationBuilder.CreateIndex(
                name: "ix_company_expenses_category_id",
                table: "company_expenses",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_company_expenses_period_type_period_start_category_id",
                table: "company_expenses",
                columns: new[] { "period_type", "period_start", "category_id" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_company_expense_categories_code",
                table: "company_expense_categories",
                column: "code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_company_expenses_company_expense_categories_category_id",
                table: "company_expenses",
                column: "category_id",
                principalTable: "company_expense_categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse a lossy downgrade, including custom groups/entries already soft-deleted.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM company_expense_categories
                        WHERE code NOT IN ('PERSONNEL', 'INFRASTRUCTURE_CLOUD', 'EQUIPMENT_IOT', 'OPERATIONS', 'OTHER')
                    ) THEN
                        RAISE EXCEPTION 'Cannot downgrade while custom expense categories exist.';
                    END IF;
                END;
                $$;
                DROP TRIGGER company_expenses_other_notes ON company_expenses;
                DROP FUNCTION validate_company_expense_other_notes();
                ALTER TABLE company_expenses ADD COLUMN category character varying(32);
                UPDATE company_expenses AS expense
                SET category = category.code
                FROM company_expense_categories AS category
                WHERE expense.category_id = category.id;
                ALTER TABLE company_expenses ALTER COLUMN category SET NOT NULL;
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_company_expenses_company_expense_categories_category_id",
                table: "company_expenses");

            migrationBuilder.DropTable(
                name: "company_expense_categories");

            migrationBuilder.DropIndex(
                name: "ix_company_expenses_category_id",
                table: "company_expenses");

            migrationBuilder.DropIndex(
                name: "ix_company_expenses_period_type_period_start_category_id",
                table: "company_expenses");

            migrationBuilder.DropColumn(
                name: "category_id",
                table: "company_expenses");

            migrationBuilder.CreateIndex(
                name: "ix_company_expenses_period_type_period_start_category",
                table: "company_expenses",
                columns: new[] { "period_type", "period_start", "category" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_company_expenses_category",
                table: "company_expenses",
                sql: "category IN ('PERSONNEL', 'INFRASTRUCTURE_CLOUD', 'EQUIPMENT_IOT', 'OPERATIONS', 'OTHER')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_company_expenses_other_notes",
                table: "company_expenses",
                sql: "category <> 'OTHER' OR amount IS NULL OR amount = 0 OR COALESCE(notes, '') ~ '[^[:space:]]'");
        }
    }
}

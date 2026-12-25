using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveEquipmentIotExpenseCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Soft delete only: amounts entered earlier stay and still count in the reported totals.
            migrationBuilder.Sql("""
                UPDATE company_expense_categories
                SET deleted_at = CURRENT_TIMESTAMP
                WHERE code = 'EQUIPMENT_IOT' AND deleted_at IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE company_expense_categories
                SET deleted_at = NULL
                WHERE code = 'EQUIPMENT_IOT';
                """);
        }
    }
}

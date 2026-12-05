using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Planned expenses no longer go through approval: they are approved on entry.
    /// Data-only migration, the model is unchanged. Rejected records are left as they were.
    /// </summary>
    [DbContext(typeof(MebiCoreDbContext))]
    [Migration("20261204100000_PlannedExpensesApprovedOnEntry")]
    public partial class PlannedExpensesApprovedOnEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE planned_expenses SET approval_status = 'APPROVED' WHERE approval_status = 'PENDING';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Which records were pending before is not kept, so there is nothing to restore.
        }
    }
}

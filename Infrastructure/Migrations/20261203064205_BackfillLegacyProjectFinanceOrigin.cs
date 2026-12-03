using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BackfillLegacyProjectFinanceOrigin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The original dossier migration could succeed with project-only finance
            // history, but left an empty string that EF cannot materialize as an enum.
            // Keep SnapshotSource and all financial/audit values; no document event
            // can be reconstructed for these pre-dossier snapshots.
            migrationBuilder.Sql("""
                ALTER TABLE project_finances DISABLE TRIGGER project_finances_append_only;

                UPDATE project_finances
                SET update_origin = 'MANUAL'
                WHERE update_origin = '';

                ALTER TABLE project_finances ENABLE TRIGGER project_finances_append_only;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Metadata normalization is intentionally retained on rollback. Restoring
            // invalid enum values would make the preceding application unreadable.
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserAiPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "user_ai_permissions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    permission_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_ai_permissions", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_ai_permissions_application_user_user_id",
                        column: x => x.user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_ai_permissions_user_id_permission_code",
                table: "user_ai_permissions",
                columns: new[] { "user_id", "permission_code" },
                unique: true);

            // Preserve existing AI document/tool permissions previously granted via roles.
            migrationBuilder.Sql("""
                INSERT INTO user_ai_permissions (user_id, permission_code, created_at)
                SELECT DISTINCT ur.user_id, p.code, NOW() AT TIME ZONE 'UTC'
                FROM "AspNetUserRoles" ur
                INNER JOIN role_policies rp ON rp.role_id = ur.role_id
                INNER JOIN policies p ON p.id = rp.policy_id
                WHERE p.code IN (
                    'Ai.ReadCompanyDocument',
                    'Ai.ReadProjectContract',
                    'Ai.ReadProjectDelivery',
                    'Ai.ReadAllProjects',
                    'Ai.ReadAccountingDocument',
                    'Ai.SendEmail'
                )
                ON CONFLICT (user_id, permission_code) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_ai_permissions");
        }
    }
}

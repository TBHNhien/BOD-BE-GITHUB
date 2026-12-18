using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_SharePoint_SyncSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sharepoint_sync_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    share_point_url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    site_hostname = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    site_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    drive_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, defaultValue: "Documents"),
                    root_folder_path = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sharepoint_sync_settings", x => x.id);
                    table.CheckConstraint("ck_sharepoint_sync_settings_drive", "drive_name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_sharepoint_sync_settings_site", "site_hostname ~ '[^[:space:]]' AND site_path ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_sharepoint_sync_settings_url", "share_point_url ~ '[^[:space:]]'");
                });

            migrationBuilder.CreateIndex(
                name: "ix_sharepoint_sync_settings_is_active",
                table: "sharepoint_sync_settings",
                column: "is_active",
                unique: true,
                filter: "is_active = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sharepoint_sync_settings");
        }
    }
}

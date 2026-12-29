using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSharePointSyncIsEnabled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_sharepoint_sync_settings_site",
                table: "sharepoint_sync_settings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sharepoint_sync_settings_url",
                table: "sharepoint_sync_settings");

            migrationBuilder.AddColumn<bool>(
                name: "is_enabled",
                table: "sharepoint_sync_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_sharepoint_sync_settings_site",
                table: "sharepoint_sync_settings",
                sql: "(site_hostname = '' AND site_path = '') OR (site_hostname ~ '[^[:space:]]' AND site_path ~ '[^[:space:]]')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sharepoint_sync_settings_url",
                table: "sharepoint_sync_settings",
                sql: "share_point_url = '' OR share_point_url ~ '[^[:space:]]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_sharepoint_sync_settings_site",
                table: "sharepoint_sync_settings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sharepoint_sync_settings_url",
                table: "sharepoint_sync_settings");

            migrationBuilder.DropColumn(
                name: "is_enabled",
                table: "sharepoint_sync_settings");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sharepoint_sync_settings_site",
                table: "sharepoint_sync_settings",
                sql: "site_hostname ~ '[^[:space:]]' AND site_path ~ '[^[:space:]]'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sharepoint_sync_settings_url",
                table: "sharepoint_sync_settings",
                sql: "share_point_url ~ '[^[:space:]]'");
        }
    }
}

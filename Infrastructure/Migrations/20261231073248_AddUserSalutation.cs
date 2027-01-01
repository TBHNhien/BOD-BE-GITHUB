using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSalutation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "salutation",
                table: "AspNetUsers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_aspnet_users_salutation",
                table: "AspNetUsers",
                sql: "salutation IN ('Anh', 'Chi', 'Ong', 'Ba')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_aspnet_users_salutation",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "salutation",
                table: "AspNetUsers");
        }
    }
}

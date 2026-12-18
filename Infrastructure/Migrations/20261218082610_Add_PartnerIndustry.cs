using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_PartnerIndustry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "crm_lead_industries",
                columns: table => new
                {
                    crm_lead_id = table.Column<long>(type: "bigint", nullable: false),
                    industry_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_crm_lead_industries", x => new { x.crm_lead_id, x.industry_id });
                    table.ForeignKey(
                        name: "fk_crm_lead_industries_crm_leads_crm_lead_id",
                        column: x => x.crm_lead_id,
                        principalTable: "crm_leads",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_crm_lead_industries_industries_industry_id",
                        column: x => x.industry_id,
                        principalTable: "industries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "partner_industries",
                columns: table => new
                {
                    partner_id = table.Column<long>(type: "bigint", nullable: false),
                    industry_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_partner_industries", x => new { x.partner_id, x.industry_id });
                    table.ForeignKey(
                        name: "fk_partner_industries_industries_industry_id",
                        column: x => x.industry_id,
                        principalTable: "industries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_partner_industries_partners_partner_id",
                        column: x => x.partner_id,
                        principalTable: "partners",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_crm_lead_industries_industry_id",
                table: "crm_lead_industries",
                column: "industry_id");

            migrationBuilder.CreateIndex(
                name: "ix_partner_industries_industry_id",
                table: "partner_industries",
                column: "industry_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_lead_industries");

            migrationBuilder.DropTable(
                name: "partner_industries");
        }
    }
}

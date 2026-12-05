using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Create_Crm_Tables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "industry_id",
                table: "partners",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_customer",
                table: "partners",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "onboarded_date",
                table: "partners",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "owner_user_id",
                table: "partners",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tax_code",
                table: "partners",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "crm_leads",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    company_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contact_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    need_description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    industry_id = table.Column<long>(type: "bigint", nullable: true),
                    priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    partner_id = table.Column<long>(type: "bigint", nullable: true),
                    notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_crm_leads", x => x.id);
                    table.CheckConstraint("ck_crm_leads_code_company_name", "code ~ '[^[:space:]]' AND company_name ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_crm_leads_application_user_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_crm_leads_industries_industry_id",
                        column: x => x.industry_id,
                        principalTable: "industries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_crm_leads_partners_partner_id",
                        column: x => x.partner_id,
                        principalTable: "partners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "crm_opportunities",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    lead_id = table.Column<long>(type: "bigint", nullable: true),
                    partner_id = table.Column<long>(type: "bigint", nullable: true),
                    opportunity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    stage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    expected_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    probability = table.Column<int>(type: "integer", nullable: false),
                    expected_close_date = table.Column<DateOnly>(type: "date", nullable: true),
                    closed_at = table.Column<DateOnly>(type: "date", nullable: true),
                    lost_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    project_id = table.Column<long>(type: "bigint", nullable: true),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_crm_opportunities", x => x.id);
                    table.CheckConstraint("ck_crm_opportunities_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_crm_opportunities_expected_value_non_negative", "expected_value >= 0");
                    table.CheckConstraint("ck_crm_opportunities_probability_range", "probability BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "fk_crm_opportunities_application_user_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_crm_opportunities_crm_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "crm_leads",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_crm_opportunities_partners_partner_id",
                        column: x => x.partner_id,
                        principalTable: "partners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_crm_opportunities_projects_project_id",
                        column: x => x.project_id,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "crm_opportunity_stage_histories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    opportunity_id = table.Column<long>(type: "bigint", nullable: false),
                    from_stage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    to_stage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    expected_value = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    probability = table.Column<int>(type: "integer", nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_crm_opportunity_stage_histories", x => x.id);
                    table.CheckConstraint("ck_crm_opportunity_stage_histories_expected_value_non_negative", "expected_value >= 0");
                    table.CheckConstraint("ck_crm_opportunity_stage_histories_probability_range", "probability BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "fk_crm_opportunity_stage_histories_application_user_changed_by",
                        column: x => x.changed_by_user_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_crm_opportunity_stage_histories_crm_opportunities_opportuni",
                        column: x => x.opportunity_id,
                        principalTable: "crm_opportunities",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_partners_industry_id",
                table: "partners",
                column: "industry_id");

            migrationBuilder.CreateIndex(
                name: "ix_partners_is_customer",
                table: "partners",
                column: "is_customer");

            migrationBuilder.CreateIndex(
                name: "ix_partners_owner_user_id",
                table: "partners",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_code",
                table: "crm_leads",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_email",
                table: "crm_leads",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_industry_id",
                table: "crm_leads",
                column: "industry_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_owner_user_id",
                table: "crm_leads",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_partner_id",
                table: "crm_leads",
                column: "partner_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_priority",
                table: "crm_leads",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_source",
                table: "crm_leads",
                column: "source");

            migrationBuilder.CreateIndex(
                name: "ix_crm_leads_status",
                table: "crm_leads",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_closed_at",
                table: "crm_opportunities",
                column: "closed_at");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_code",
                table: "crm_opportunities",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_expected_close_date",
                table: "crm_opportunities",
                column: "expected_close_date");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_lead_id",
                table: "crm_opportunities",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_opportunity_type",
                table: "crm_opportunities",
                column: "opportunity_type");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_owner_user_id",
                table: "crm_opportunities",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_partner_id",
                table: "crm_opportunities",
                column: "partner_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_project_id",
                table: "crm_opportunities",
                column: "project_id",
                unique: true,
                filter: "project_id IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunities_stage",
                table: "crm_opportunities",
                column: "stage");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunity_stage_histories_changed_by_user_id",
                table: "crm_opportunity_stage_histories",
                column: "changed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_opportunity_stage_histories_opportunity_id_changed_at",
                table: "crm_opportunity_stage_histories",
                columns: new[] { "opportunity_id", "changed_at" },
                descending: new[] { false, true });

            migrationBuilder.AddForeignKey(
                name: "fk_partners_application_user_owner_user_id",
                table: "partners",
                column: "owner_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_partners_industries_industry_id",
                table: "partners",
                column: "industry_id",
                principalTable: "industries",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_partners_application_user_owner_user_id",
                table: "partners");

            migrationBuilder.DropForeignKey(
                name: "fk_partners_industries_industry_id",
                table: "partners");

            migrationBuilder.DropTable(
                name: "crm_opportunity_stage_histories");

            migrationBuilder.DropTable(
                name: "crm_opportunities");

            migrationBuilder.DropTable(
                name: "crm_leads");

            migrationBuilder.DropIndex(
                name: "ix_partners_industry_id",
                table: "partners");

            migrationBuilder.DropIndex(
                name: "ix_partners_is_customer",
                table: "partners");

            migrationBuilder.DropIndex(
                name: "ix_partners_owner_user_id",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "industry_id",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "is_customer",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "onboarded_date",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "owner_user_id",
                table: "partners");

            migrationBuilder.DropColumn(
                name: "tax_code",
                table: "partners");
        }
    }
}

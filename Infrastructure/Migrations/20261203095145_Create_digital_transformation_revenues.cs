using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Create_digital_transformation_revenues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "digital_transformation_revenues",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    province_id = table.Column<long>(type: "bigint", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    revenue = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_digital_transformation_revenues", x => x.id);
                    table.CheckConstraint("ck_digital_transformation_revenues_period", "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1");
                    table.CheckConstraint("ck_digital_transformation_revenues_revenue", "revenue >= 0 AND revenue <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "fk_digital_transformation_revenues_vietnam_provinces_province_",
                        column: x => x.province_id,
                        principalTable: "vietnam_provinces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_digital_transformation_revenues_period_start",
                table: "digital_transformation_revenues",
                column: "period_start");

            migrationBuilder.CreateIndex(
                name: "ix_digital_transformation_revenues_province_id",
                table: "digital_transformation_revenues",
                column: "province_id");

            migrationBuilder.CreateIndex(
                name: "ix_digital_transformation_revenues_province_id_period_start",
                table: "digital_transformation_revenues",
                columns: new[] { "province_id", "period_start" },
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "digital_transformation_revenues");
        }
    }
}

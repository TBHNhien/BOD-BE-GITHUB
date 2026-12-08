using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AllowMultipleDigitalTransformationCustomersPerProvince : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The retired monthly revenue source is intentionally removed, including its data.
            migrationBuilder.DropTable(
                name: "digital_transformation_revenues");

            migrationBuilder.DropIndex(
                name: "ix_partners_dt_province_id",
                table: "partners");

            migrationBuilder.CreateIndex(
                name: "ix_partners_province_id",
                table: "partners",
                column: "province_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Never delete or merge customers to restore the former province uniqueness rule.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT province_id
                        FROM partners
                        WHERE is_digital_transformation = true AND deleted_at IS NULL
                        GROUP BY province_id
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot roll back: multiple active digital transformation customers share a province. Keep the new schema or resolve the customers explicitly before rollback.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropIndex(
                name: "ix_partners_province_id",
                table: "partners");

            // Recreates the former schema only; dropped revenue records cannot be recovered here.
            migrationBuilder.CreateTable(
                name: "digital_transformation_revenues",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleter_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    province_id = table.Column<long>(type: "bigint", nullable: false),
                    revenue = table.Column<decimal>(type: "numeric(19,2)", precision: 19, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_digital_transformation_revenues", x => x.id);
                    table.CheckConstraint("ck_digital_transformation_revenues_period", "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1");
                    table.CheckConstraint("ck_digital_transformation_revenues_revenue", "revenue >= 0 AND revenue <> 'NaN'::numeric");
                });

            migrationBuilder.CreateIndex(
                name: "ix_partners_dt_province_id",
                table: "partners",
                column: "province_id",
                unique: true,
                filter: "is_digital_transformation = true AND deleted_at IS NULL");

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
    }
}

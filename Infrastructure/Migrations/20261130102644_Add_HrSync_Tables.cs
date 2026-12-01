using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Add_HrSync_Tables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "hr_departments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    external_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    parent_external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    manager_external_employee_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_synced_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hr_departments", x => x.id);
                    table.CheckConstraint("ck_hr_departments_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_hr_departments_source_external_id", "external_source ~ '[^[:space:]]' AND external_id ~ '[^[:space:]]'");
                });

            migrationBuilder.CreateTable(
                name: "hr_sync_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    external_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sync_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    trigger_source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    triggered_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    cursor_used_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    next_cursor_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    departments_upserted = table.Column<int>(type: "integer", nullable: false),
                    departments_deactivated = table.Column<int>(type: "integer", nullable: false),
                    employees_upserted = table.Column<int>(type: "integer", nullable: false),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error_message = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hr_sync_logs", x => x.id);
                    table.CheckConstraint("ck_hr_sync_logs_counts_non_negative", "departments_upserted >= 0 AND departments_deactivated >= 0 AND employees_upserted >= 0");
                });

            migrationBuilder.CreateTable(
                name: "hr_employees",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    external_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    employee_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    full_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    department_id = table.Column<long>(type: "bigint", nullable: true),
                    department_external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    department_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    department_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    manager_external_employee_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    job_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    join_date = table.Column<DateOnly>(type: "date", nullable: false),
                    resign_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_deleted_at_source = table.Column<bool>(type: "boolean", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_synced_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<long>(type: "bigint", nullable: true),
                    last_modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hr_employees", x => x.id);
                    table.CheckConstraint("ck_hr_employees_code_name", "employee_code ~ '[^[:space:]]' AND full_name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_hr_employees_source_external_id", "external_source ~ '[^[:space:]]' AND external_id ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_hr_employees_hr_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "hr_departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_hr_departments_code",
                table: "hr_departments",
                column: "code");

            migrationBuilder.CreateIndex(
                name: "ix_hr_departments_external_source_external_id",
                table: "hr_departments",
                columns: new[] { "external_source", "external_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hr_departments_is_active",
                table: "hr_departments",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_department_id",
                table: "hr_employees",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_employee_code",
                table: "hr_employees",
                column: "employee_code");

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_external_source_external_id",
                table: "hr_employees",
                columns: new[] { "external_source", "external_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_join_date",
                table: "hr_employees",
                column: "join_date");

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_manager_external_employee_id",
                table: "hr_employees",
                column: "manager_external_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_resign_date",
                table: "hr_employees",
                column: "resign_date");

            migrationBuilder.CreateIndex(
                name: "ix_hr_employees_status",
                table: "hr_employees",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_hr_sync_logs_external_source_status_completed_at",
                table: "hr_sync_logs",
                columns: new[] { "external_source", "status", "completed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_hr_sync_logs_started_at",
                table: "hr_sync_logs",
                column: "started_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hr_employees");

            migrationBuilder.DropTable(
                name: "hr_sync_logs");

            migrationBuilder.DropTable(
                name: "hr_departments");
        }
    }
}

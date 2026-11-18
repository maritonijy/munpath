using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MunPath.Migrations
{
    /// <inheritdoc />
    public partial class AddSystemEvaluations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("INSERT INTO \"Roles\" (role_name) VALUES ('Admin') ON CONFLICT (role_name) DO NOTHING;");

            migrationBuilder.CreateTable(
                name: "system_evaluations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    respondent_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    respondent_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    position = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    evaluation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    ratings_json = table.Column<string>(type: "text", nullable: false),
                    comments = table.Column<string>(type: "text", nullable: true),
                    action_taken = table.Column<string>(type: "text", nullable: true),
                    overall_recommendation = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    submitted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_evaluations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_system_evaluations_submitted_at_utc",
                table: "system_evaluations",
                column: "submitted_at_utc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "system_evaluations");

            migrationBuilder.Sql("DELETE FROM \"Roles\" WHERE role_name = 'Admin' AND NOT EXISTS (SELECT 1 FROM \"User\" WHERE role_name = 'Admin');");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MunPath.Migrations
{
    /// <inheritdoc />
    public partial class AdminManagementSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "created_at_utc",
                table: "User",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "User",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "school_id",
                table: "User",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "admin_activity_logs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    actor_user_id = table.Column<int>(type: "integer", nullable: true),
                    actor_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    actor_role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    entity_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_activity_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "admin_assessment_questions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    question_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    section = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    category = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    prompt = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    instructions = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: true),
                    order_index = table.Column<int>(type: "integer", nullable: false),
                    weight = table.Column<int>(type: "integer", nullable: false),
                    max_score = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    superseded_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_assessment_questions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "admin_program_profiles",
                columns: table => new
                {
                    program_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    description = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: true),
                    typical_duration = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    career_paths = table.Column<string>(type: "character varying(1600)", maxLength: 1600, nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_program_profiles", x => x.program_code);
                });

            migrationBuilder.CreateTable(
                name: "admin_schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    sector = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    address = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    website = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_schools", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "admin_assessment_question_options",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    question_id = table.Column<int>(type: "integer", nullable: false),
                    label = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    value = table.Column<int>(type: "integer", nullable: false),
                    is_correct = table.Column<bool>(type: "boolean", nullable: false),
                    order_index = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_assessment_question_options", x => x.Id);
                    table.ForeignKey(
                        name: "FK_admin_assessment_question_options_admin_assessment_question~",
                        column: x => x.question_id,
                        principalTable: "admin_assessment_questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_User_school_id",
                table: "User",
                column: "school_id");

            migrationBuilder.CreateIndex(
                name: "IX_admin_activity_logs_category",
                table: "admin_activity_logs",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_admin_activity_logs_created_at_utc",
                table: "admin_activity_logs",
                column: "created_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_admin_assessment_question_options_question_id",
                table: "admin_assessment_question_options",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "IX_admin_assessment_questions_question_key_version",
                table: "admin_assessment_questions",
                columns: new[] { "question_key", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_admin_assessment_questions_section_is_active",
                table: "admin_assessment_questions",
                columns: new[] { "section", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_admin_schools_name",
                table: "admin_schools",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_User_admin_schools_school_id",
                table: "User",
                column: "school_id",
                principalTable: "admin_schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_User_admin_schools_school_id",
                table: "User");

            migrationBuilder.DropTable(
                name: "admin_activity_logs");

            migrationBuilder.DropTable(
                name: "admin_assessment_question_options");

            migrationBuilder.DropTable(
                name: "admin_program_profiles");

            migrationBuilder.DropTable(
                name: "admin_schools");

            migrationBuilder.DropTable(
                name: "admin_assessment_questions");

            migrationBuilder.DropIndex(
                name: "IX_User_school_id",
                table: "User");

            migrationBuilder.DropColumn(
                name: "created_at_utc",
                table: "User");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "User");

            migrationBuilder.DropColumn(
                name: "school_id",
                table: "User");
        }
    }
}

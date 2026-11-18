using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MunPath.Migrations;

[DbContext(typeof(MunPath.Data.ApplicationDbContext))]
[Migration("20261118000000_AddStudentRoadmapProgress")]
public partial class AddStudentRoadmapProgress : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "student_roadmap_progress",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                user_id = table.Column<int>(type: "integer", nullable: false),
                program_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                lesson_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_student_roadmap_progress", x => x.Id);
                table.ForeignKey(
                    name: "FK_student_roadmap_progress_User_user_id",
                    column: x => x.user_id,
                    principalTable: "User",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_student_roadmap_progress_user_id_program_code_lesson_id",
            table: "student_roadmap_progress",
            columns: new[] { "user_id", "program_code", "lesson_id" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "student_roadmap_progress");
    }
}

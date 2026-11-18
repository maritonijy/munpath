using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MunPath.Data;

#nullable disable

namespace MunPath.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261118000000_AddAssessmentHistory")]
public partial class AddAssessmentHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "assessment_history",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", Npgsql.EntityFrameworkCore.PostgreSQL.Metadata.NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                user_id = table.Column<int>(type: "integer", nullable: false),
                assessment_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                answers_json = table.Column<string>(type: "jsonb", nullable: false),
                interest_profile_json = table.Column<string>(type: "jsonb", nullable: false),
                recommendations_json = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_assessment_history", x => x.Id);
                table.ForeignKey("FK_assessment_history_User_user_id", x => x.user_id, "User", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_assessment_history_user_id_completed_at_utc",
            table: "assessment_history",
            columns: new[] { "user_id", "completed_at_utc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "assessment_history");
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MunPath.Migrations;

[DbContext(typeof(MunPath.Data.ApplicationDbContext))]
[Migration("20261119000000_AddExperienceToRoadmapProgress")]
public partial class AddExperienceToRoadmapProgress : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "experience_points",
            table: "student_roadmap_progress",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "experience_points",
            table: "student_roadmap_progress");
    }
}

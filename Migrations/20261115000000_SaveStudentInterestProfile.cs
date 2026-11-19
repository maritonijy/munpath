using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace MunPath.Migrations
{
    [DbContext(typeof(MunPath.Data.ApplicationDbContext))]
    [Migration("20261115000000_SaveStudentInterestProfile")]
    public partial class SaveStudentInterestProfile : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "interest_profile",
                table: "student_academic_record",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "interest_profile",
                table: "student_academic_record");
        }
    }
}

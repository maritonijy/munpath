using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MunPath.Migrations;

public partial class AddSchoolProgramOfferings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "institution_type",
            table: "admin_schools",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "High school");

        migrationBuilder.Sql("UPDATE admin_schools SET institution_type = 'College' WHERE name IN ('Christ the King College of Science and Technology', 'Colegio de Muntinlupa', 'FEU Alabang', 'International Electronics and Technical Institute (IETI) – Alabang', 'Lyceum of Alabang', 'Pamantasan ng Lungsod ng Muntinlupa (PLMun)', 'Saint Bernadette College of Alabang', 'San Beda College Alabang', 'San Beda College – Alabang', 'South Mansfield College', 'STI College Alabang', 'West Bay College');");

        migrationBuilder.CreateTable(
            name: "admin_school_program_offerings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                school_id = table.Column<int>(type: "integer", nullable: false),
                program_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                detail = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_admin_school_program_offerings", x => x.Id);
                table.ForeignKey(
                    name: "FK_admin_school_program_offerings_admin_schools_school_id",
                    column: x => x.school_id,
                    principalTable: "admin_schools",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_admin_school_program_offerings_school_id_program_code",
            table: "admin_school_program_offerings",
            columns: new[] { "school_id", "program_code" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "admin_school_program_offerings");
        migrationBuilder.DropColumn(name: "institution_type", table: "admin_schools");
    }
}

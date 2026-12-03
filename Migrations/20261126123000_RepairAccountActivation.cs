using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MunPath.Migrations
{
    public partial class RepairAccountActivation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The admin module added is_active with a column default of false, which
            // marked every account that already existed as deactivated.
            migrationBuilder.Sql("UPDATE \"User\" SET is_active = TRUE WHERE is_active = FALSE;");
            migrationBuilder.Sql("ALTER TABLE \"User\" ALTER COLUMN is_active SET DEFAULT TRUE;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE \"User\" ALTER COLUMN is_active SET DEFAULT FALSE;");
        }
    }
}

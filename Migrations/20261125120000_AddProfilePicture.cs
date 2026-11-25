using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MunPath.Migrations;

public partial class AddProfilePicture : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(
            name: "profile_picture",
            table: "User",
            type: "bytea",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "profile_picture",
            table: "User");
    }
}

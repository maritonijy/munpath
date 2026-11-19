using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MunPath.Migrations
{
    /// <inheritdoc />
    public partial class AddSecurityAttackCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "security_attack_counters",
                columns: table => new
                {
                    attack_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    attack_category = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    event_count = table.Column<long>(type: "bigint", nullable: false),
                    first_detected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_detected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_attack_counters", x => x.attack_type);
                });

            migrationBuilder.CreateIndex(
                name: "IX_security_attack_counters_attack_category",
                table: "security_attack_counters",
                column: "attack_category");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "security_attack_counters");
        }
    }
}

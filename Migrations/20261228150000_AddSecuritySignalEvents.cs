using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MunPath.Migrations;

public partial class AddSecuritySignalEvents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "security_signal_events",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                attack_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                attack_category = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                user_id = table.Column<int>(type: "integer", nullable: true),
                route_feature = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                result = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_security_signal_events", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_security_signal_events_attack_category",
            table: "security_signal_events",
            column: "attack_category");

        migrationBuilder.CreateIndex(
            name: "IX_security_signal_events_attack_type",
            table: "security_signal_events",
            column: "attack_type");

        migrationBuilder.CreateIndex(
            name: "IX_security_signal_events_occurred_at_utc",
            table: "security_signal_events",
            column: "occurred_at_utc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "security_signal_events");
    }
}

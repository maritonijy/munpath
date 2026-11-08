using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MunPath.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleActiveEmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_email_verifications_user_id",
                table: "email_verifications");

            migrationBuilder.Sql(
                """
                WITH ranked_verifications AS (
                    SELECT "Id",
                           ROW_NUMBER() OVER (
                               PARTITION BY user_id
                               ORDER BY expires_at_utc DESC, created_at_utc DESC, "Id" DESC
                           ) AS row_number
                    FROM email_verifications
                    WHERE is_used = false
                )
                UPDATE email_verifications AS verification
                SET is_used = true
                FROM ranked_verifications
                WHERE verification."Id" = ranked_verifications."Id"
                  AND ranked_verifications.row_number > 1;
                """);

            migrationBuilder.CreateTable(
                name: "munpath_tokens",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expiration = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_used = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    user_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_munpath_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_munpath_tokens_User_user_id",
                        column: x => x.user_id,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_email_verifications_user_id_unused",
                table: "email_verifications",
                column: "user_id",
                unique: true,
                filter: "\"is_used\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_munpath_tokens_token_hash",
                table: "munpath_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_munpath_tokens_user_id",
                table: "munpath_tokens",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "munpath_tokens");

            migrationBuilder.DropIndex(
                name: "IX_email_verifications_user_id_unused",
                table: "email_verifications");

            migrationBuilder.CreateIndex(
                name: "IX_email_verifications_user_id",
                table: "email_verifications",
                column: "user_id");
        }
    }
}

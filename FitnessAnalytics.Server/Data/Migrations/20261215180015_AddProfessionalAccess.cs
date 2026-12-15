using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProfessionalAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE public.exercises DROP CONSTRAINT IF EXISTS exercises_name_key;
                DROP INDEX IF EXISTS public.ix_exercises_name;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "professional_code",
                schema: "public",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "owner_id",
                table: "exercises",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "professional_audits",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    owner_id = table.Column<int>(type: "integer", nullable: false),
                    professional_id = table.Column<int>(type: "integer", nullable: true),
                    scope = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_professional_audits", x => x.id);
                    table.ForeignKey(
                        name: "fk_professional_audits_users_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_professional_audits_users_professional_id",
                        column: x => x.professional_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "professional_links",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<int>(type: "integer", nullable: false),
                    professional_id = table.Column<int>(type: "integer", nullable: false),
                    scope = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_professional_links", x => x.id);
                    table.ForeignKey(
                        name: "fk_professional_links_users_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_professional_links_users_professional_id",
                        column: x => x.professional_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_professional_code",
                schema: "public",
                table: "users",
                column: "professional_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_exercises_owner_id_name",
                table: "exercises",
                columns: new[] { "owner_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_professional_audits_owner_id_created_at",
                table: "professional_audits",
                columns: new[] { "owner_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_professional_audits_professional_id",
                table: "professional_audits",
                column: "professional_id");

            migrationBuilder.CreateIndex(
                name: "ix_professional_links_owner_id_professional_id_scope",
                schema: "public",
                table: "professional_links",
                columns: new[] { "owner_id", "professional_id", "scope" },
                unique: true,
                filter: "revoked_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_professional_links_professional_id",
                schema: "public",
                table: "professional_links",
                column: "professional_id");

            migrationBuilder.AddForeignKey(
                name: "fk_exercises_users_owner_id",
                table: "exercises",
                column: "owner_id",
                principalSchema: "public",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_exercises_users_owner_id",
                table: "exercises");

            migrationBuilder.DropTable(
                name: "professional_audits");

            migrationBuilder.DropTable(
                name: "professional_links",
                schema: "public");

            migrationBuilder.DropIndex(
                name: "ix_users_professional_code",
                schema: "public",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_exercises_owner_id_name",
                table: "exercises");

            migrationBuilder.DropColumn(
                name: "professional_code",
                schema: "public",
                table: "users");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "exercises");

            migrationBuilder.CreateIndex(
                name: "ix_exercises_name",
                table: "exercises",
                column: "name",
                unique: true);
        }
    }
}

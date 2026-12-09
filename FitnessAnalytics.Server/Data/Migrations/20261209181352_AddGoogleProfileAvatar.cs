using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGoogleProfileAvatar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "avatar_url",
                schema: "public",
                table: "users",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "avatar_url",
                schema: "public",
                table: "users");
        }
    }
}

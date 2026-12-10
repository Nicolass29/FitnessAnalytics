using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations;

public partial class AddFitnessGoal : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "fitness_goal", schema: "public", table: "users",
            type: "character varying(20)", maxLength: 20, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "fitness_goal", schema: "public", table: "users");
    }
}

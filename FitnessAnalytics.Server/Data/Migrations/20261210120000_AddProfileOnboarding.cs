using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations;

public partial class AddProfileOnboarding : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "contact_email", schema: "public", table: "users",
            type: "character varying(200)", maxLength: 200, nullable: true);
        migrationBuilder.AddColumn<bool>(name: "onboarding_completed", schema: "public", table: "users",
            type: "boolean", nullable: false, defaultValue: false);
        migrationBuilder.Sql("""
            UPDATE public.users u SET onboarding_completed = TRUE
            WHERE u.birth_date <= CURRENT_DATE AND u.sex IS NOT NULL AND u.height_m BETWEEN 0.5 AND 2.8
              AND EXISTS (SELECT 1 FROM public.body_evaluations e WHERE e.user_id = u.id)
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "contact_email", schema: "public", table: "users");
        migrationBuilder.DropColumn(name: "onboarding_completed", schema: "public", table: "users");
    }
}

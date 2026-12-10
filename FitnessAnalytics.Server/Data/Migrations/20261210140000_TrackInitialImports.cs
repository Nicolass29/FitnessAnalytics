using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations;

public partial class TrackInitialImports : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(name: "measurements_imported", schema: "public", table: "users",
            type: "boolean", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>(name: "workouts_imported", schema: "public", table: "users",
            type: "boolean", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>(name: "is_profile_weight_only", table: "body_evaluations",
            type: "boolean", nullable: false, defaultValue: false);

        migrationBuilder.Sql("""
            UPDATE public.users u SET measurements_imported = TRUE
            WHERE EXISTS (SELECT 1 FROM public.body_evaluations e WHERE e.user_id = u.id);

            UPDATE public.users u SET workouts_imported = TRUE
            WHERE EXISTS (SELECT 1 FROM public.workouts w WHERE w.user_id = u.id);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "measurements_imported", schema: "public", table: "users");
        migrationBuilder.DropColumn(name: "workouts_imported", schema: "public", table: "users");
        migrationBuilder.DropColumn(name: "is_profile_weight_only", table: "body_evaluations");
    }
}

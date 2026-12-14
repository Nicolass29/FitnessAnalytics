using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEvaluationCircumferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "body_type",
                table: "body_evaluations",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "chest_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "fat_mass_kg",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "head_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "hip_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "lean_mass_kg",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "left_arm_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "left_calf_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "left_thigh_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "neck_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "right_arm_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "right_calf_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "right_thigh_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "shoulder_cm",
                table: "body_evaluations",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "body_type",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "chest_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "fat_mass_kg",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "head_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "hip_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "lean_mass_kg",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "left_arm_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "left_calf_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "left_thigh_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "neck_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "right_arm_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "right_calf_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "right_thigh_cm",
                table: "body_evaluations");

            migrationBuilder.DropColumn(
                name: "shoulder_cm",
                table: "body_evaluations");
        }
    }
}

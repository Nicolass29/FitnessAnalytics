using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessAnalytics.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdultConfirmationAndEvaluationAge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "adult_confirmed_at",
                schema: "public",
                table: "users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "age_years",
                table: "body_evaluations",
                type: "integer",
                nullable: true);

            // Mantém a idade histórica sem exigir que a conta informe novamente seus dados.
            migrationBuilder.Sql("""
                UPDATE public.body_evaluations AS evaluation
                SET age_years = EXTRACT(YEAR FROM age(evaluation.evaluated_on, account.birth_date))::integer
                FROM public.users AS account
                WHERE account.id = evaluation.user_id
                  AND account.birth_date <= evaluation.evaluated_on
                  AND EXTRACT(YEAR FROM age(evaluation.evaluated_on, account.birth_date)) BETWEEN 0 AND 130;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "adult_confirmed_at",
                schema: "public",
                table: "users");

            migrationBuilder.DropColumn(
                name: "age_years",
                table: "body_evaluations");
        }
    }
}

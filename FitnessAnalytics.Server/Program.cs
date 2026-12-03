using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using Microsoft.EntityFrameworkCore;
namespace FitnessAnalytics.Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

            // O usuário "fixo" só existe em desenvolvimento. Em produção, sem
            // autenticação implementada, a aplicação falha em vez de expor dados.
            if (builder.Environment.IsDevelopment())
            {
                builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
                builder.Services.AddScoped<IUserService, UserService>();
                builder.Services.AddScoped<IEvaluationService, EvaluationService>();
                builder.Services.AddScoped<IDietService, DietService>();
                builder.Services.AddScoped<IBodyAnalysisService, BodyAnalysisService>();
                builder.Services.AddScoped<IMealLogService, MealLogService>();
                builder.Services.AddScoped<IDietSpreadsheetService, DietSpreadsheetService>();
                builder.Services.AddScoped<IWorkoutService, WorkoutService>();
                builder.Services.AddScoped<IWorkoutSessionService,WorkoutSessionService>();
                builder.Services.AddScoped<IWorkoutSpreadsheetService, WorkoutSpreadsheetService>();
                builder.Services.AddScoped<IWorkoutImportService, WorkoutImportService>();


            }
            builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();


            // add Services to the container.
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<ApiContext>(options =>
                options.UseNpgsql(connectionString)
                    .UseSnakeCaseNamingConvention());
            var corsPolicy = "default";
            builder.Services.AddCors(options =>
            {
                options.AddPolicy(corsPolicy, policy =>
                {
                    policy.AllowAnyOrigin()
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                });
            });
            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            app.UseHttpsRedirection();
            app.UseCors(corsPolicy);
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseExceptionHandler();
            app.MapControllers();
            app.MapFallbackToFile("/index.html");
            app.Run();
        }
    }
}

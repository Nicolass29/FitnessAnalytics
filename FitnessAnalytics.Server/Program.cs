using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Models;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using Microsoft.EntityFrameworkCore;
namespace FitnessAnalytics.Server
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            const string initDbOption = "--init-dev-db";
            var initDevDatabase = args.Contains(initDbOption);
            var builder = WebApplication.CreateBuilder(args.Where(arg => arg != initDbOption).ToArray());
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
                builder.Services.AddScoped<IWorkoutSessionService, WorkoutSessionService>();
                builder.Services.AddScoped<IWorkoutSpreadsheetService, WorkoutSpreadsheetService>();
                builder.Services.AddScoped<IWorkoutImportService, WorkoutImportService>();
            }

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
            if (initDevDatabase)
            {
                if (!app.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException("Use --init-dev-db somente em Development.");
                }

                await InitializeDevDatabaseAsync(app.Services, app.Configuration);
                return;
            }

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
            await app.RunAsync();
        }

        private static async Task InitializeDevDatabaseAsync(IServiceProvider services, IConfiguration configuration)
        {
            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
            {
                throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection antes de inicializar o banco.");
            }

            var email = configuration["DevUser:Email"]?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(email))
            {
                throw new InvalidOperationException("Configure DevUser:Email antes de inicializar o banco.");
            }

            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
            await db.Database.EnsureCreatedAsync();
            if (!await db.Users.AnyAsync(user => user.Email.ToLower() == email))
            {
                db.Users.Add(new User { Name = "Usuário demo", Email = email });
                await db.SaveChangesAsync();
            }

            Console.WriteLine("Banco de desenvolvimento pronto.");
        }
    }
}

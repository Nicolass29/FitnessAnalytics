using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Authentication;
using Microsoft.AspNetCore.Mvc;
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

            var frontendOrigin = builder.Configuration["Frontend:Origin"];
            builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
            {
                if (string.IsNullOrWhiteSpace(frontendOrigin)) return;
                if (!Uri.TryCreate(frontendOrigin, UriKind.Absolute, out var origin) ||
                    origin.Scheme != Uri.UriSchemeHttps || origin.PathAndQuery != "/" ||
                    origin.Fragment.Length != 0 || origin.UserInfo.Length != 0)
                    throw new InvalidOperationException("Configure Frontend:Origin como uma origem HTTPS.");

                policy.WithOrigins(origin.GetLeftPart(UriPartial.Authority))
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders("Content-Disposition")
                    .AllowCredentials();
            }));

            builder.Services.AddFitnessAuthentication(builder.Configuration);
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<IdentityRegistration>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<ProfilePhotoService>();
            builder.Services.AddScoped<IEvaluationService, EvaluationService>();
            builder.Services.AddScoped<IDietService, DietService>();
            builder.Services.AddScoped<IBodyAnalysisService, BodyAnalysisService>();
            builder.Services.AddScoped<IMealLogService, MealLogService>();
            builder.Services.AddScoped<IDietSpreadsheetService, DietSpreadsheetService>();
            builder.Services.AddScoped<IWorkoutService, WorkoutService>();
            builder.Services.AddScoped<IWorkoutSessionService, WorkoutSessionService>();
            builder.Services.AddScoped<IWorkoutSpreadsheetService, WorkoutSpreadsheetService>();
            builder.Services.AddScoped<IWorkoutImportService, WorkoutImportService>();

            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<ApiContext>(options =>
                options.UseNpgsql(connectionString, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "public"))
                    .UseSnakeCaseNamingConvention());
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                options.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
            });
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
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseExceptionHandler();
            app.UseRouting();
            app.UseCors();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers().RequireAuthorization();
            app.MapFallbackToFile("/index.html");
            await app.RunAsync();
        }

        private static async Task InitializeDevDatabaseAsync(IServiceProvider services, IConfiguration configuration)
        {
            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
            {
                throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection antes de inicializar o banco.");
            }

            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
            await db.Database.MigrateAsync();

            Console.WriteLine("Banco de desenvolvimento pronto.");
        }
    }
}

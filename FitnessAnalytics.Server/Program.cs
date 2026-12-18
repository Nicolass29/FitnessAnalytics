using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Middleware;
using FitnessAnalytics.Server.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using FitnessAnalytics.Server.Service;
using FitnessAnalytics.Server.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;
using System.Threading.RateLimiting;
namespace FitnessAnalytics.Server
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            const string initDbOption = "--init-dev-db";
            const string migrateDbOption = "--migrate-db";
            var initDevDatabase = args.Contains(initDbOption);
            var migrateDatabase = args.Contains(migrateDbOption);
            var builder = WebApplication.CreateBuilder(args.Where(arg => arg != initDbOption && arg != migrateDbOption).ToArray());

            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            if (migrateDatabase)
                connectionString = builder.Configuration.GetConnectionString("Migrations") ?? connectionString;

            if (builder.Environment.IsProduction() && !string.IsNullOrWhiteSpace(connectionString))
            {
                var postgres = new NpgsqlConnectionStringBuilder(connectionString)
                {
                    IncludeErrorDetail = false,
                    LogParameters = false
                };
                connectionString = postgres.ConnectionString;
            }

            builder.Services.AddDbContext<ApiContext>(options =>
                options.UseNpgsql(connectionString, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "public"))
                    .UseSnakeCaseNamingConvention());

            if (initDevDatabase || migrateDatabase)
            {
                if (initDevDatabase && !builder.Environment.IsDevelopment())
                    throw new InvalidOperationException("Use --init-dev-db somente em Development.");
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("Configure a conexão PostgreSQL antes de aplicar as migrations.");

                await using var migrationApp = builder.Build();
                await using var scope = migrationApp.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
                try
                {
                    await db.Database.MigrateAsync();
                }
                catch (Exception error) when (builder.Environment.IsProduction())
                {
                    var cause = error.GetBaseException();
                    Console.Error.WriteLine($"Falha na migration do PostgreSQL ({cause.GetType().Name}, SQLSTATE {(cause as PostgresException)?.SqlState ?? "indisponível"}).");
                    Environment.ExitCode = 1;
                    return;
                }
                Console.WriteLine("Migrations do PostgreSQL aplicadas.");
                return;
            }

            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddFitnessRequestLimits();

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
            builder.Services.AddSingleton(_ => PartitionedRateLimiter.Create<string, string>(email =>
                RateLimitPartition.GetSlidingWindowLimiter(email, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromHours(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0
                })));
            builder.Services.AddHttpClient<RegistrationEmail>(client => client.Timeout = TimeSpan.FromSeconds(10))
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            var dataProtection = builder.Services.AddDataProtection();
            if (builder.Configuration.GetValue<bool>("Pilot:Enabled"))
                dataProtection.SetApplicationName("FitnessAnalytics.Pilot");

            var keysDirectory = builder.Configuration["Hosting:DataProtectionKeysDirectory"];
            if (!string.IsNullOrWhiteSpace(keysDirectory))
            {
                if (!Path.IsPathFullyQualified(keysDirectory) || !Directory.Exists(keysDirectory))
                    throw new InvalidOperationException("Hosting:DataProtectionKeysDirectory deve ser um diretório absoluto existente.");

                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysDirectory));
            }

            var proxyAddress = builder.Configuration["Hosting:TrustedProxy"];
            var publicOriginSetting = builder.Configuration["Hosting:PublicOrigin"];
            Uri? publicOrigin = null;
            if (!string.IsNullOrWhiteSpace(publicOriginSetting) &&
                (!Uri.TryCreate(publicOriginSetting, UriKind.Absolute, out publicOrigin) ||
                    publicOrigin.Scheme != Uri.UriSchemeHttps || publicOrigin.PathAndQuery != "/" ||
                    publicOrigin.UserInfo.Length > 0 || publicOrigin.Fragment.Length > 0))
                throw new InvalidOperationException("Hosting:PublicOrigin deve ser uma origem HTTPS.");

            if (!string.IsNullOrWhiteSpace(proxyAddress))
            {
                if (!IPAddress.TryParse(proxyAddress, out var proxy))
                    throw new InvalidOperationException("Hosting:TrustedProxy deve ser o endereço IP do proxy local.");

                builder.Services.Configure<ForwardedHeadersOptions>(options =>
                {
                    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                    options.KnownIPNetworks.Clear();
                    options.KnownProxies.Clear();
                    options.KnownProxies.Add(proxy);
                });
            }
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<IdentityRegistration>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<ProfilePhotoService>();
            builder.Services.AddScoped<FitnessAnalytics.Server.Service.AccountDataService>();
            builder.Services.AddScoped<IEvaluationService, EvaluationService>();
            builder.Services.AddScoped<IDietService, DietService>();
            builder.Services.AddScoped<IBodyAnalysisService, BodyAnalysisService>();
            builder.Services.AddScoped<IMealLogService, MealLogService>();
            builder.Services.AddScoped<IDietSpreadsheetService, DietSpreadsheetService>();
            builder.Services.AddScoped<IWorkoutService, WorkoutService>();
            builder.Services.AddScoped<IWorkoutSessionService, WorkoutSessionService>();
            builder.Services.AddScoped<IWorkoutSpreadsheetService, WorkoutSpreadsheetService>();
            builder.Services.AddScoped<IWorkoutImportService, WorkoutImportService>();

            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                options.Filters.Add<AdultConfirmationFilter>();
                options.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
            });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            if (!string.IsNullOrWhiteSpace(proxyAddress))
                app.UseForwardedHeaders();

            if (publicOrigin is not null)
            {
                var publicHost = publicOrigin.IsDefaultPort
                    ? new HostString(publicOrigin.IdnHost)
                    : new HostString(publicOrigin.IdnHost, publicOrigin.Port);
                app.Use((context, next) =>
                {
                    if (string.Equals(context.Request.Host.Host, publicHost.Host, StringComparison.OrdinalIgnoreCase))
                    {
                        context.Request.Host = publicHost;
                        context.Request.Scheme = Uri.UriSchemeHttps;
                    }

                    return next(context);
                });
            }

            app.UseFitnessSecurityHeaders(publicOrigin);
            if (app.Environment.IsProduction()) app.UseHsts();
            app.UseHttpsRedirection();
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseExceptionHandler();
            app.UseRouting();
            app.UseRequestTimeouts();
            app.UseCors();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseRateLimiter();
            app.MapControllers().RequireAuthorization();
            app.MapGet("/healthz", async (ApiContext db, HttpContext context, CancellationToken ct) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return await db.Database.CanConnectAsync(ct)
                    ? Results.Ok()
                    : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }).AllowAnonymous();
            app.MapFallbackToFile("/index.html");
            await app.RunAsync();
        }

    }
}

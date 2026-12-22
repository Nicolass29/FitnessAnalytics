using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Data
{
    public class ApiContext : IdentityDbContext<User, IdentityRole<int>, int>
    {
        public ApiContext(DbContextOptions<ApiContext> options) : base(options)
        {
        }

        public DbSet<UserIdentity> UserIdentities => Set<UserIdentity>();
        public DbSet<ProfessionalLink> ProfessionalLinks => Set<ProfessionalLink>();
        public DbSet<ProfessionalAudit> ProfessionalAudits => Set<ProfessionalAudit>();
        public DbSet<ProfilePhoto> ProfilePhotos => Set<ProfilePhoto>();
        public DbSet<BodyEvaluation> BodyEvaluations => Set<BodyEvaluation>();
        public DbSet<BodyConsentDecision> BodyConsentDecisions => Set<BodyConsentDecision>();

        public DbSet<Diet> Diets => Set<Diet>();
        public DbSet<Meal> Meals => Set<Meal>();
        public DbSet<MealFood> MealFoods => Set<MealFood>();
        public DbSet<MealLog> MealLogs => Set<MealLog>();

        public DbSet<Exercise> Exercises => Set<Exercise>();
        public DbSet<Workout> Workouts => Set<Workout>();
        public DbSet<WorkoutExercise> WorkoutExercises => Set<WorkoutExercise>();
        public DbSet<WorkoutSession> WorkoutSessions => Set<WorkoutSession>();
        public DbSet<SetLog> SetLogs => Set<SetLog>();
        public DbSet<WorkoutVersion> WorkoutVersions => Set<WorkoutVersion>();
        public DbSet<WorkoutVersionExercise> WorkoutVersionExercises => Set<WorkoutVersionExercise>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<BodyConsentDecision>(e =>
            {
                e.ToTable("body_consent_decisions", "public");
                e.HasOne<User>().WithMany().HasForeignKey(d => d.UserId);
                e.HasIndex(d => new { d.UserId, d.Id });
                e.Property(d => d.Version).HasMaxLength(32);
            });

            modelBuilder.Entity<IdentityRole<int>>().ToTable("identity_roles", "public");
            modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("identity_role_claims", "public");
            modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("identity_user_claims", "public");
            modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("identity_user_logins", "public");
            modelBuilder.Entity<IdentityUserRole<int>>().ToTable("identity_user_roles", "public");
            modelBuilder.Entity<IdentityUserToken<int>>().ToTable("identity_user_tokens", "public");

            // ---------- Usuário ----------
            modelBuilder.Entity<User>(e =>
            {
                e.ToTable("users", "public");

                e.Property(x => x.Name).HasMaxLength(120).IsRequired();
                e.Property(x => x.ContactEmail).HasMaxLength(200);
                e.Property(x => x.FitnessGoal).HasMaxLength(20);
                e.Property(x => x.OnboardingCompleted).HasDefaultValue(false);
                e.HasIndex(x => x.ProfessionalCode).IsUnique();
                e.Property(x => x.AvatarUrl).HasMaxLength(2048);
                e.Property(x => x.Email).HasMaxLength(200).IsRequired();
                e.HasIndex(x => x.Email).IsUnique();
                e.HasIndex(x => x.NormalizedEmail).IsUnique().HasDatabaseName("ix_users_normalized_email");
                e.HasIndex(x => x.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
                e.Property(x => x.HeightM).HasPrecision(3, 2);
                e.Property(x => x.Sex)
                    .HasConversion(new ValueConverter<Sex, string>(
                        sex => sex.ToString().ToLowerInvariant(),
                        value => Enum.Parse<Sex>(value, true)))
                    .HasMaxLength(10);
            });

            modelBuilder.Entity<ProfessionalLink>(e =>
            {
                e.ToTable("professional_links", "public");
                e.HasOne(link => link.Owner).WithMany().HasForeignKey(link => link.OwnerId);
                e.HasOne(link => link.Professional).WithMany().HasForeignKey(link => link.ProfessionalId);
                e.Property(link => link.RevokedAt).IsConcurrencyToken();
                e.HasIndex(link => new { link.OwnerId, link.ProfessionalId, link.Scope })
                    .IsUnique().HasFilter("revoked_at IS NULL");
            });

            modelBuilder.Entity<ProfessionalAudit>(e =>
            {
                e.HasOne<User>().WithMany().HasForeignKey(entry => entry.OwnerId);
                e.HasOne(entry => entry.Professional).WithMany().HasForeignKey(entry => entry.ProfessionalId)
                    .OnDelete(DeleteBehavior.SetNull);
                e.HasIndex(entry => new { entry.OwnerId, entry.CreatedAt });
            });

            modelBuilder.Entity<ProfilePhoto>(e =>
            {
                e.ToTable("profile_photos", "public");
                e.HasKey(photo => photo.UserId);
                e.Property(photo => photo.UserId).ValueGeneratedNever();
                e.Property(photo => photo.ContentType).HasMaxLength(20);
                e.HasOne<User>().WithOne().HasForeignKey<ProfilePhoto>(photo => photo.UserId);
            });

            modelBuilder.Entity<UserIdentity>(e =>
            {
                e.ToTable("user_identities", "public");
                e.HasKey(i => new { i.Issuer, i.Subject });
                e.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId);
            });

            // ---------- Peso e medidas ----------
            modelBuilder.Entity<BodyEvaluation>(e =>
            {
                e.Property(x => x.WeightKg).HasPrecision(5, 2);
                e.Property(x => x.IsProfileWeightOnly).IsConcurrencyToken();
                e.Property(x => x.BodyFatPct).HasPrecision(4, 2);
                e.Property(x => x.MuscleMassKg).HasPrecision(5, 2);
                e.Property(x => x.HeadCm).HasPrecision(5, 2);
                e.Property(x => x.NeckCm).HasPrecision(5, 2);
                e.Property(x => x.ShoulderCm).HasPrecision(5, 2);
                e.Property(x => x.ChestCm).HasPrecision(5, 2);
                e.Property(x => x.HipCm).HasPrecision(5, 2);
                e.Property(x => x.LeftArmCm).HasPrecision(5, 2);
                e.Property(x => x.RightArmCm).HasPrecision(5, 2);
                e.Property(x => x.LeftThighCm).HasPrecision(5, 2);
                e.Property(x => x.RightThighCm).HasPrecision(5, 2);
                e.Property(x => x.LeftCalfCm).HasPrecision(5, 2);
                e.Property(x => x.RightCalfCm).HasPrecision(5, 2);
                e.Property(x => x.LeanMassKg).HasPrecision(5, 2);
                e.Property(x => x.FatMassKg).HasPrecision(5, 2);
                e.Property(x => x.BodyType).HasMaxLength(12);
                e.Property(x => x.WaistCm).HasPrecision(5, 2);
                e.Property(x => x.Bmi).HasPrecision(4, 2);

                // Consultas do histórico/gráficos: por usuário, ordenadas por data
                e.HasIndex(x => new { x.UserId, x.Date }).IsUnique();
                e.Property(x => x.Date)
                    .HasColumnName("evaluated_on");
            });

            // ---------- Dieta ----------
            modelBuilder.Entity<Diet>(e =>
            {
                e.Property(x => x.Goal).HasMaxLength(80).IsRequired();
            });

            modelBuilder.Entity<Meal>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(80).IsRequired();
                e.Property(m => m.Time).HasColumnName("meal_time");
            });

            modelBuilder.Entity<MealFood>(e =>
            {
                e.Property(x => x.Description).HasMaxLength(200).IsRequired();
            });

            modelBuilder.Entity<MealLog>(e =>
            {
                // Uma refeição só pode ser concluída uma vez por dia
                e.HasIndex(x => new { x.MealId, x.Date }).IsUnique();
                e.Property(m => m.Date).HasColumnName("logged_on");
            });

            // ---------- Treino ----------
            modelBuilder.Entity<Exercise>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(120).IsRequired();
                e.HasIndex(x => new { x.OwnerId, x.Name }).IsUnique();
                e.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.MuscleGroup).HasMaxLength(60);
            });

            modelBuilder.Entity<Workout>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(60).IsRequired();
                e.Property(x => x.Focus).HasMaxLength(120);
                e.Property(w => w.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp without time zone")
                .HasDefaultValueSql("NOW()");
            });

            modelBuilder.Entity<WorkoutExercise>(e =>
            {
                e.Property(x => x.TargetReps).HasMaxLength(20).IsRequired();

                // Não permite apagar um exercício do catálogo que está em uso
                e.HasOne(x => x.Exercise)
                    .WithMany()
                    .HasForeignKey(x => x.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.TargetDurationSeconds)
                    .HasColumnName("target_duration_seconds");

                e.Property(x => x.TargetDistanceKm)
                    .HasColumnName("target_distance_km");

                e.Property(x => x.TargetSpeedKmh)
                    .HasColumnName("target_speed_kmh");

                e.Property(x => x.TargetInclinePercent)
                    .HasColumnName("target_incline_percent");
            });

            modelBuilder.Entity<WorkoutSession>(e =>
            {
                e.HasIndex(x => new { x.UserId, x.Date });

                e.Property(x => x.Date)
                    .HasColumnName("performed_on");

                e.HasOne(x => x.Workout)
                    .WithMany()
                    .HasForeignKey(x => x.WorkoutId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.User)
                    .WithMany(u => u.WorkoutSessions)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.WorkoutVersion)
                    .WithMany()
                    .HasForeignKey(x => x.WorkoutVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SetLog>(e =>
            {
                e.Property(x => x.WeightKg).HasPrecision(6, 2);

                // Histórico de carga por exercício ao longo do tempo
                e.HasIndex(x => new { x.ExerciseId, x.SessionId });

                e.HasOne(x => x.Exercise)
                    .WithMany()
                    .HasForeignKey(x => x.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<WorkoutVersion>(e =>
            {
                e.ToTable("workout_versions");

                e.Property(x => x.VersionNumber)
                    .HasColumnName("version_number");

                e.Property(x => x.IsCurrent)
                    .HasColumnName("is_current");

                e.Property(x => x.CreatedAt)
                    .HasColumnName("created_at")
                    .HasColumnType("timestamp with time zone");

                e.HasIndex(x => new { x.WorkoutId, x.VersionNumber })
                    .IsUnique();

                e.HasIndex(x => x.WorkoutId)
                    .IsUnique()
                    .HasFilter("is_current = TRUE");

                e.HasOne(x => x.Workout)
                    .WithMany(x => x.Versions)
                    .HasForeignKey(x => x.WorkoutId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<WorkoutVersionExercise>(e =>
            {
                e.ToTable("workout_version_exercises");

                e.Property(x => x.WorkoutVersionId)
                    .HasColumnName("workout_version_id");

                e.Property(x => x.ExerciseId)
                    .HasColumnName("exercise_id");

                e.Property(x => x.TargetSets)
                    .HasColumnName("target_sets");

                e.Property(x => x.TargetReps)
                    .HasColumnName("target_reps")
                    .HasMaxLength(20)
                    .IsRequired();

                e.Property(x => x.RestSeconds)
                    .HasColumnName("rest_seconds");

                e.Property(x => x.SortOrder)
                    .HasColumnName("sort_order");

                e.Property(x => x.TargetDurationSeconds)
                    .HasColumnName("target_duration_seconds");

                e.Property(x => x.TargetDistanceKm)
                    .HasColumnName("target_distance_km")
                    .HasPrecision(10, 2);

                e.Property(x => x.TargetSpeedKmh)
                    .HasColumnName("target_speed_kmh")
                    .HasPrecision(10, 2);

                e.Property(x => x.TargetInclinePercent)
                    .HasColumnName("target_incline_percent")
                    .HasPrecision(10, 2);

                e.HasIndex(x => new { x.WorkoutVersionId, x.ExerciseId })
                    .IsUnique();

                e.HasOne(x => x.WorkoutVersion)
                    .WithMany(x => x.Exercises)
                    .HasForeignKey(x => x.WorkoutVersionId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Exercise)
                    .WithMany()
                    .HasForeignKey(x => x.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

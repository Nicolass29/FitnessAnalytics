using System.Data;
using System.IO.Compression;
using System.Text.Json;
using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Service;

public sealed class AccountDataService(ApiContext db, ICurrentUserService currentUser)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<Stream> ExportAsync(CancellationToken ct)
    {
        var id = await currentUser.GetUserIdAsync(ct);
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct) : null;
        var output = new MemoryStream();
        try
        {
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                var profile = await db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => new
                {
                    u.Id, u.Name, u.Email, u.ContactEmail, u.FitnessGoal, u.Sex, u.HeightM, u.AdultConfirmedAt,
                    LegacyBirthDate = u.BirthDate, u.CreatedAt, u.AvatarUrl
                }).SingleAsync(ct);
                await WriteAsync(zip, "perfil.json", profile, ct);
                var consent = db.BodyConsentDecisions.Where(d => d.UserId == id).OrderBy(d => d.Id)
                    .Select(d => new { d.Version, d.Granted, d.RecordedAt });
                await WriteAsync(zip, "consentimento-corporal.json", consent.AsAsyncEnumerable(), ct);
                var photo = await db.ProfilePhotos.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == id, ct);
                if (photo is not null)
                {
                    await using var entry = zip.CreateEntry(photo.ContentType == "image/png" ? "foto.png" : "foto.jpg").Open();
                    await entry.WriteAsync(photo.Content, ct);
                }

                var evaluations = db.BodyEvaluations.AsNoTracking().Where(e => e.UserId == id).OrderBy(e => e.Date)
                    .Select(e => new
                    {
                        e.Id, e.Date, e.CreatedAt, e.IsProfileWeightOnly, e.AgeYears, e.WeightKg, e.BodyFatPct, e.Bmi,
                        e.MuscleMassKg, e.LeanMassKg, e.FatMassKg, e.BasalMetabolism, e.BodyType, e.WaistCm, e.HeadCm,
                        e.NeckCm, e.ShoulderCm, e.ChestCm, e.HipCm, e.LeftArmCm, e.RightArmCm, e.LeftThighCm,
                        e.RightThighCm, e.LeftCalfCm, e.RightCalfCm
                    });
                await WriteAsync(zip, "avaliacoes.json", evaluations.AsAsyncEnumerable(), ct);

                var diets = db.Diets.AsNoTracking().Where(d => d.UserId == id).OrderBy(d => d.Id).Select(d => new
                {
                    d.Id, d.Goal, d.DailyCalories, d.ProteinGoalG, d.IsActive, d.ArchivedAt,
                    Meals = d.Meals.OrderBy(m => m.SortOrder).Select(m => new
                    {
                        m.Id, m.Name, m.Time, m.SortOrder,
                        Foods = m.Foods.OrderBy(f => f.SortOrder).Select(f => f.Description).ToList(),
                        Logs = m.Logs.OrderBy(l => l.Date).Select(l => new { l.Date, l.CompletedAt }).ToList()
                    }).ToList()
                }).AsSplitQuery();
                await WriteAsync(zip, "dietas.json", diets.AsAsyncEnumerable(), ct);

                var workouts = db.Workouts.AsNoTracking().Where(w => w.UserId == id).OrderBy(w => w.Id).Select(w => new
                {
                    w.Id, w.Name, w.Focus, w.IsActive, w.CreatedAt,
                    Exercises = w.Exercises.OrderBy(e => e.SortOrder).Select(e => new
                    {
                        e.ExerciseId, e.Exercise.Name, e.Exercise.Type, e.TargetSets, e.TargetReps, e.RestSeconds,
                        e.TargetDurationSeconds, e.TargetDistanceKm, e.TargetSpeedKmh, e.TargetInclinePercent
                    }).ToList(),
                    Versions = w.Versions.OrderBy(v => v.VersionNumber).Select(v => new
                    {
                        v.Id, v.VersionNumber, v.IsCurrent, v.CreatedAt,
                        Exercises = v.Exercises.OrderBy(e => e.SortOrder).Select(e => new
                        {
                            e.ExerciseId, e.Exercise.Name, e.Exercise.Type, e.TargetSets, e.TargetReps, e.RestSeconds,
                            e.TargetDurationSeconds, e.TargetDistanceKm, e.TargetSpeedKmh, e.TargetInclinePercent
                        }).ToList()
                    }).ToList()
                }).AsSplitQuery();
                await WriteAsync(zip, "fichas-de-treino.json", workouts.AsAsyncEnumerable(), ct);
                var sessions = db.WorkoutSessions.AsNoTracking().Where(s => s.UserId == id).OrderBy(s => s.Date)
                    .Select(s => new
                    {
                        s.Date, s.FinishedAt, s.WorkoutId, s.WorkoutVersionId, Workout = s.Workout.Name,
                        Sets = s.Sets.OrderBy(set => set.Id).Select(set => new
                        {
                            set.ExerciseId, set.Exercise.Name, set.SetNumber, set.WeightKg, set.Reps,
                            set.DurationSeconds, set.DistanceKm, set.AverageSpeedKmh, set.InclinePercent
                        }).ToList()
                    });
                await WriteAsync(zip, "sessoes-de-treino.json", sessions.AsAsyncEnumerable(), ct);

                var links = db.ProfessionalLinks.AsNoTracking().Where(l => l.OwnerId == id || l.ProfessionalId == id)
                    .OrderBy(l => l.CreatedAt).Select(l => new
                    {
                        l.Scope, l.CreatedAt, l.AcceptedAt, l.RevokedAt, IsOwner = l.OwnerId == id
                    });
                await WriteAsync(zip, "vinculos-profissionais.json", links.AsAsyncEnumerable(), ct);
                var audit = db.ProfessionalAudits.AsNoTracking().Where(a => a.OwnerId == id || a.ProfessionalId == id)
                    .OrderBy(a => a.CreatedAt).Select(a => new
                    {
                        a.Scope, a.CreatedAt, IsOwner = a.OwnerId == id
                    });
                await WriteAsync(zip, "atividade-profissional.json", audit.AsAsyncEnumerable(), ct);
            }
            if (transaction is not null) await transaction.CommitAsync(ct);
            output.Position = 0;
            return output;
        }
        catch
        {
            await output.DisposeAsync();
            throw;
        }
    }

    public async Task DeleteAsync(CancellationToken ct)
    {
        var id = await currentUser.GetUserIdAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Bloqueia novas referências à conta enquanto seus dados são removidos.
        await db.Users.FromSqlInterpolated($"SELECT * FROM public.users WHERE id = {id} FOR UPDATE")
            .AsNoTracking().ToListAsync(ct);

        var legacyExerciseIds = await db.WorkoutExercises.Where(e => e.Workout.UserId == id).Select(e => e.ExerciseId)
            .Union(db.WorkoutVersionExercises.Where(e => e.WorkoutVersion.Workout.UserId == id).Select(e => e.ExerciseId))
            .Union(db.SetLogs.Where(s => s.Session.UserId == id).Select(s => s.ExerciseId)).ToListAsync(ct);

        await db.WorkoutSessions.Where(s => s.UserId == id).ExecuteDeleteAsync(ct);
        await db.Workouts.Where(w => w.UserId == id).ExecuteDeleteAsync(ct);
        await db.Exercises.Where(e => e.OwnerId == id || (e.OwnerId == null && legacyExerciseIds.Contains(e.Id)
            && !db.WorkoutExercises.Any(w => w.ExerciseId == e.Id)
            && !db.WorkoutVersionExercises.Any(w => w.ExerciseId == e.Id)
            && !db.SetLogs.Any(s => s.ExerciseId == e.Id))).ExecuteDeleteAsync(ct);
        await db.Users.Where(u => u.Id == id).ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static async Task WriteAsync<T>(ZipArchive zip, string name, T value, CancellationToken ct)
    {
        await using var entry = zip.CreateEntry(name).Open();
        await JsonSerializer.SerializeAsync(entry, value, Json, ct);
    }
}

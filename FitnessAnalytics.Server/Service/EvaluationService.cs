using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Evaluations;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Helpers;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FitnessAnalytics.Server.Services;

public class EvaluationService : IEvaluationService
{
    // Se o seu DbContext gerado pelo scaffold tiver outro nome, ajuste aqui.
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public EvaluationService(ApiContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<EvaluationResponse>> GetAllAsync(CancellationToken ct, int? limit = null)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var query = _db.BodyEvaluations
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.Date);

        var evaluations = await (limit.HasValue ? query.Take(limit.Value) : query).ToListAsync(ct);
        if (evaluations.Count == 0) return [];

        var profile = await GetProfileAsync(userId, ct);
        return evaluations.Select(e => ToResponse(e, profile)).ToList();
    }

    public async Task<EvaluationResponse> GetByIdAsync(int id, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var evaluation = await _db.BodyEvaluations
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId, ct)
            ?? throw EvaluationNotFound();

        return ToResponse(evaluation, await GetProfileAsync(userId, ct));
    }

    public async Task<EvaluationResponse> CreateAsync(SaveEvaluationRequest request, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        // [Required] no DTO garante que estes dois valores existem
        var date = request.Date!.Value;
        await EnsureDateIsAvailableAsync(userId, date, ignoreEvaluationId: null, ct);

        var profile = await GetProfileAsync(userId, ct);
        var evaluation = new BodyEvaluation { UserId = userId };
        ApplyRequest(evaluation, request, profile?.HeightM);

        _db.BodyEvaluations.Add(evaluation);
        await SaveChangesAsync(ct);

        return ToResponse(evaluation, profile);
    }

    public async Task<int> ImportAsync(IReadOnlyList<EvaluationImportItem> items, CancellationToken ct)
    {
        if (items.Count == 0) return 0;

        var userId = await _currentUser.GetUserIdAsync(ct);
        var dates = items.Select(item => item.Evaluation.Date!.Value).ToArray();
        var existing = await _db.BodyEvaluations.Where(e => e.UserId == userId && dates.Contains(e.Date))
            .ToDictionaryAsync(e => e.Date, ct);
        if (existing.Values.Any(evaluation => !evaluation.IsProfileWeightOnly))
        {
            throw new ConflictException("Uma das datas da planilha já contém uma avaliação registrada. Revise a planilha novamente.");
        }

        var profile = await GetProfileAsync(userId, ct);
        foreach (var item in items)
        {
            var isNew = !existing.TryGetValue(item.Evaluation.Date!.Value, out var evaluation);
            evaluation ??= new BodyEvaluation { UserId = userId };
            ApplyRequest(evaluation, item.Evaluation, profile?.HeightM);
            if (isNew) _db.BodyEvaluations.Add(evaluation);
        }
        var user = await _db.Users.SingleAsync(user => user.Id == userId, ct);
        user.MeasurementsImported = true;
        await SaveChangesAsync(ct);
        return items.Count;
    }

    public async Task<EvaluationSummaryResponse> GetSummaryAsync(CancellationToken ct)
    {
        var history = await GetAllAsync(ct);

        return new EvaluationSummaryResponse
        {
            Weight = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.WeightKg))),
            BodyFat = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.BodyFatPct))),
            MuscleMass = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.MuscleMassKg))),
            Waist = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.WaistCm))),
            LeanMass = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.LeanMassKg))),
            FatMass = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.FatMassKg))),
            BasalMetabolism = BuildMetric(history.Select(e => new MetricPoint(e.Date, e.BasalMetabolism)))
        };
    }

    public async Task<EvaluationEvolutionResponse> GetEvolutionAsync(int months, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = today.AddMonths(-months);

        var profile = await GetProfileAsync(userId, ct);
        var rows = await _db.BodyEvaluations
            .AsNoTracking()
            .Where(e => e.UserId == userId && e.Date >= from)
            .OrderBy(e => e.Date)
            .ToListAsync(ct);

        return new EvaluationEvolutionResponse
        {
            Months = months,
            From = from,
            To = today,
            Weight = BuildSeries(rows.Select(r => new MetricPoint(r.Date, r.WeightKg))),
            BodyFat = BuildSeries(rows.Select(r => new MetricPoint(r.Date, BodyComposition.Calculate(r, profile).FatPercent))),
            MuscleMass = BuildSeries(rows.Select(r => new MetricPoint(r.Date, r.MuscleMassKg))),
            Waist = BuildSeries(rows.Select(r => new MetricPoint(r.Date, r.WaistCm)))
        };
    }

    public async Task<EvaluationResponse> UpdateAsync(int id, SaveEvaluationRequest request, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var evaluation = await _db.BodyEvaluations
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId, ct)
            ?? throw EvaluationNotFound();

        var date = request.Date!.Value;
        await EnsureDateIsAvailableAsync(userId, date, ignoreEvaluationId: id, ct);
        var profile = await GetProfileAsync(userId, ct);
        ApplyRequest(evaluation, request, profile?.HeightM);

        await SaveChangesAsync(ct);

        return ToResponse(evaluation, profile);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var deleted = await _db.BodyEvaluations
            .Where(e => e.Id == id && e.UserId == userId)
            .ExecuteDeleteAsync(ct);

        if (deleted == 0)
        {
            throw EvaluationNotFound();
        }
    }

    // ---------------------------------------------------------------
    // Métodos auxiliares
    // ---------------------------------------------------------------

    // Regra: uma avaliação por usuário por dia.
    // A constraint única do banco continua sendo a garantia final.
    private async Task EnsureDateIsAvailableAsync(
        int userId, DateOnly date, int? ignoreEvaluationId, CancellationToken ct)
    {
        var exists = await _db.BodyEvaluations.AnyAsync(
            e => e.UserId == userId
                 && e.Date == date
                 && e.Id != ignoreEvaluationId,
            ct);

        if (exists)
        {
            throw new ConflictException("Já existe uma avaliação registrada nesta data.");
        }
    }

    // IMC = peso / altura². Usa a altura do perfil do usuário.
    // Sem altura cadastrada, não dá para calcular e o IMC fica vazio.
    private Task<EvaluationProfile?> GetProfileAsync(int userId, CancellationToken ct) =>
        _db.Users
            .Where(u => u.Id == userId)
            .Select(u => new EvaluationProfile(u.Sex, u.HeightM))
            .FirstOrDefaultAsync(ct);

    internal static decimal? CalculateBmi(decimal weightKg, decimal? heightM)
    {
        if (heightM is null or <= 0)
        {
            return null;
        }

        var bmi = Math.Round(weightKg / (heightM.Value * heightM.Value), 2);
        return bmi < 100 ? bmi : null;
    }

    private static void ApplyRequest(BodyEvaluation evaluation, SaveEvaluationRequest request, decimal? heightM)
    {
        if (request.AgeYearsProvided || evaluation.Date != request.Date)
            evaluation.AgeYears = request.AgeYears;
        evaluation.Date = request.Date!.Value;
        evaluation.WeightKg = request.WeightKg!.Value;
        evaluation.BodyFatPct = request.BodyFatPct;
        evaluation.MuscleMassKg = request.MuscleMassKg;
        evaluation.WaistCm = request.WaistCm;
        evaluation.Bmi = request.Bmi ?? CalculateBmi(evaluation.WeightKg, heightM);
        evaluation.BasalMetabolism = request.BasalMetabolism;
        evaluation.IsProfileWeightOnly = false;
        evaluation.BodyType = request.BodyType;
        evaluation.HeadCm = request.HeadCm;
        evaluation.NeckCm = request.NeckCm;
        evaluation.ShoulderCm = request.ShoulderCm;
        evaluation.ChestCm = request.ChestCm;
        evaluation.HipCm = request.HipCm;
        evaluation.LeftArmCm = request.LeftArmCm;
        evaluation.RightArmCm = request.RightArmCm;
        evaluation.LeftThighCm = request.LeftThighCm;
        evaluation.RightThighCm = request.RightThighCm;
        evaluation.LeftCalfCm = request.LeftCalfCm;
        evaluation.RightCalfCm = request.RightCalfCm;
        evaluation.LeanMassKg = request.LeanMassKg;
        evaluation.FatMassKg = request.FatMassKg;
    }

    // Trata o caso de duas requisições simultâneas na mesma data
    private async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("A avaliação foi alterada. Recarregue os dados e tente novamente.");
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Já existe uma avaliação registrada nesta data.");
        }
    }

    private static NotFoundException EvaluationNotFound() =>
        new("Avaliação não encontrada.");

    private static EvaluationResponse ToResponse(BodyEvaluation e, EvaluationProfile? profile)
    {
        var composition = BodyComposition.Calculate(e, profile);
        var estimated = new List<string>();
        if (e.BodyFatPct is null && composition.FatPercent is not null) estimated.Add("bodyFatPct");
        if (e.FatMassKg is null && composition.FatMass is not null) estimated.Add("fatMassKg");
        if (e.LeanMassKg is null && composition.LeanMass is not null) estimated.Add("leanMassKg");
        if (e.BasalMetabolism is null && composition.BasalMetabolism is not null) estimated.Add("basalMetabolism");

        return new EvaluationResponse
        {
            Id = e.Id,
            IsProfileWeightOnly = e.IsProfileWeightOnly,
            AgeYears = e.AgeYears,
            Date = e.Date,
            WeightKg = e.WeightKg,
            BodyFatPct = composition.FatPercent,
            LeanMassKg = composition.LeanMass,
            FatMassKg = composition.FatMass,
            MuscleMassKg = e.MuscleMassKg,
            WaistCm = e.WaistCm,
            Bmi = e.Bmi,
            BasalMetabolism = composition.BasalMetabolism,
            BodyType = e.BodyType,
            EstimatedFields = estimated,
            HeadCm = e.HeadCm,
            NeckCm = e.NeckCm,
            ShoulderCm = e.ShoulderCm,
            ChestCm = e.ChestCm,
            HipCm = e.HipCm,
            LeftArmCm = e.LeftArmCm,
            RightArmCm = e.RightArmCm,
            LeftThighCm = e.LeftThighCm,
            RightThighCm = e.RightThighCm,
            LeftCalfCm = e.LeftCalfCm,
            RightCalfCm = e.RightCalfCm,
            CreatedAt = e.CreatedAt
        };
    }
    // Ponto do histórico de uma medida (o valor pode não ter sido informado)
    private sealed record MetricPoint(DateOnly Date, decimal? Value);

    // Recebe os pontos da mais recente para a mais antiga
    private static MetricSummary? BuildMetric(IEnumerable<MetricPoint> orderedDesc)
    {
        // Só avaliações em que esta medida foi informada
        var points = orderedDesc.Where(p => p.Value is not null).ToList();

        var current = points.FirstOrDefault();
        if (current is null)
        {
            return null;
        }

        // Referência: a avaliação mais recente com pelo menos 1 mês de diferença
        var limit = current.Date.AddMonths(-1);
        var reference = points.FirstOrDefault(p => p.Date <= limit);

        return new MetricSummary
        {
            Value = current.Value!.Value,
            Date = current.Date,
            Variation = reference is null
                ? null
                : Math.Round(current.Value.Value - reference.Value!.Value, 2),
            ComparedWith = reference?.Date
        };
    }
    // Monta uma série descartando as avaliações em que a medida não foi informada
    private static List<EvolutionPoint> BuildSeries(IEnumerable<MetricPoint> points) =>
        points
            .Where(p => p.Value is not null)
            .Select(p => new EvolutionPoint { Date = p.Date, Value = p.Value!.Value })
            .ToList();

}

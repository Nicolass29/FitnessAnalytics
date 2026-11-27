using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.BodyAnalysis;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Helpers;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Services;

public class BodyAnalysisService : IBodyAnalysisService
{
    private const string Male = "male";
    private const string Female = "female";

    // Se o nome do seu DbContext for outro, ajuste aqui.
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public BodyAnalysisService(ApiContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<BodyAnalysisResponse> GetAsync(CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.BirthDate, u.Sex, u.HeightM })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        // Da avaliação mais recente para a mais antiga
        var rows = await _db.BodyEvaluations
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.Date)
            .Select(e => new EvalRow(
                e.Date, e.WeightKg, e.BodyFatPct, e.MuscleMassKg,
                e.WaistCm, e.Bmi, e.BasalMetabolism))
            .ToListAsync(ct);

        var age = AgeCalculator.FromBirthDate(user.BirthDate);
        var sex = user.Sex?.ToString().ToLowerInvariant();
        var isAdult = age is >= 18;

        var response = new BodyAnalysisResponse
        {
            Profile = new AnalysisProfile { Age = age, Sex = user.Sex?.ToString().ToLowerInvariant(), HeightM = user.HeightM },
            MissingProfileFields = GetMissingProfileFields(user.BirthDate, sex, user.HeightM)
        };

        if (rows.Count == 0)
        {
            return response;
        }

        response.EvaluationDate = rows[0].Date;
        response.Bmi = BuildBmi(rows[0], user.HeightM, age);
        response.BodyFat = BuildBodyFat(rows, sex, isAdult);
        response.MuscleMass = BuildMuscleMass(rows);
        response.Waist = BuildWaist(rows, sex, isAdult);
        response.BasalMetabolism = BuildBasalMetabolism(rows, user.HeightM, age, sex);
        response.Insights = BuildInsights(response.Bmi);

        return response;
    }

    // ---------------------------------------------------------------
    // Indicadores
    // ---------------------------------------------------------------

    private static Indicator? BuildBmi(EvalRow latest, decimal? heightM, int? age)
    {
        // Prefere calcular com a altura atual do perfil.
        // Sem altura, usa o IMC gravado na avaliação, se houver.
        decimal? bmi = heightM is > 0
            ? Math.Round(latest.WeightKg / (heightM.Value * heightM.Value), 2)
            : latest.Bmi;

        if (bmi is null)
        {
            return null;
        }

        var indicator = new Indicator { Value = bmi.Value, Date = latest.Date };

        // As faixas da OMS valem para adultos de 18 a 59 anos
        if (age is >= 18 and < 60)
        {
            var (label, status, description) = ClassifyBmi(bmi.Value);
            indicator.Classification = label;
            indicator.Status = status;
            indicator.Description = description;
        }
        else
        {
            indicator.Description = age is null
                ? "Informe a data de nascimento no perfil para classificar o IMC."
                : "A classificação padrão do IMC não se aplica a esta faixa etária.";
        }

        return indicator;
    }

    private static Indicator? BuildBodyFat(List<EvalRow> rows, string? sex, bool isAdult)
    {
        var latest = Latest(rows, r => r.BodyFatPct);
        if (latest is null)
        {
            return null;
        }

        var indicator = new Indicator { Value = latest.Value.Value, Date = latest.Value.Date };

        var result = isAdult ? ClassifyBodyFat(latest.Value.Value, sex) : null;
        if (result is null)
        {
            indicator.Description =
                "Para classificar, é preciso informar sexo e idade (adulto) no perfil.";
            return indicator;
        }

        indicator.Classification = result.Value.Label;
        indicator.Status = result.Value.Status;
        indicator.Description =
            "Faixa de referência para adultos (escala ACE). O resultado varia conforme o método de medição.";
        return indicator;
    }

    private static Indicator? BuildMuscleMass(List<EvalRow> rows)
    {
        var latest = Latest(rows, r => r.MuscleMassKg);
        if (latest is null)
        {
            return null;
        }

        // Sem classificação: não há faixa confiável sem saber o método de medição
        return new Indicator
        {
            Value = latest.Value.Value,
            Date = latest.Value.Date,
            Description = "Acompanhe a evolução da massa muscular nas próximas avaliações."
        };
    }

    private static Indicator? BuildWaist(List<EvalRow> rows, string? sex, bool isAdult)
    {
        var latest = Latest(rows, r => r.WaistCm);
        if (latest is null)
        {
            return null;
        }

        var indicator = new Indicator { Value = latest.Value.Value, Date = latest.Value.Date };

        var result = isAdult ? ClassifyWaist(latest.Value.Value, sex) : null;
        if (result is null)
        {
            indicator.Description =
                "Para classificar, é preciso informar sexo e idade (adulto) no perfil.";
            return indicator;
        }

        indicator.Classification = result.Value.Label;
        indicator.Status = result.Value.Status;
        indicator.Description =
            "Referência da OMS para circunferência abdominal em adultos, por sexo.";
        return indicator;
    }

    private static BasalMetabolismIndicator? BuildBasalMetabolism(
        List<EvalRow> rows, decimal? heightM, int? age, string? sex)
    {
        // 1) Valor informado pelo usuário (ex.: de uma bioimpedância)
        var stored = rows.FirstOrDefault(r => r.BasalMetabolism is not null);
        if (stored is not null)
        {
            return new BasalMetabolismIndicator
            {
                Value = stored.BasalMetabolism!.Value,
                Date = stored.Date,
                Status = "neutral",
                Description = "Energia que o organismo usa em repouso por dia, conforme sua avaliação.",
                IsEstimated = false
            };
        }

        // 2) Estimativa pela fórmula de Mifflin-St Jeor
        if (heightM is not > 0 || age is null || (sex != Male && sex != Female))
        {
            return null;
        }

        var heightCm = heightM.Value * 100m;
        var estimate = 10m * rows[0].WeightKg + 6.25m * heightCm - 5m * age.Value
                       + (sex == Male ? 5m : -161m);

        return new BasalMetabolismIndicator
        {
            Value = Math.Round(estimate),
            Date = rows[0].Date,
            Status = "neutral",
            Description = "Estimativa pela fórmula de Mifflin-St Jeor, a partir do seu peso, altura, idade e sexo.",
            IsEstimated = true
        };
    }

    private static List<Insight> BuildInsights(Indicator? bmi)
    {
        var insights = new List<Insight>();

        if (bmi?.Classification is not null)
        {
            insights.Add(bmi.Status == "success"
                ? new Insight
                {
                    Status = "success",
                    Title = "IMC dentro da faixa de referência",
                    Message = "Lembre que o IMC não diferencia massa muscular de gordura corporal."
                }
                : new Insight
                {
                    Status = "warning",
                    Title = "IMC fora da faixa de referência",
                    Message = "O resultado merece atenção, mas o IMC não diferencia massa muscular de gordura corporal."
                });
        }

        insights.Add(new Insight
        {
            Status = "success",
            Title = "Acompanhe a composição corporal",
            Message = "Avaliar peso, gordura, massa muscular e medidas em conjunto oferece uma visão mais completa."
        });

        return insights;
    }

    // ---------------------------------------------------------------
    // Classificações (referências gerais, não são diagnóstico)
    // ---------------------------------------------------------------

    private static (string Label, string Status, string Description) ClassifyBmi(decimal bmi)
    {
        const string obesity =
            "Seu IMC está em uma faixa que merece acompanhamento. Converse com um profissional de saúde para uma avaliação completa.";

        return bmi switch
        {
            < 18.5m => ("Abaixo do peso", "warning",
                "Seu IMC está abaixo da faixa considerada adequada para adultos."),
            < 25m => ("Peso adequado", "success",
                "Seu IMC está dentro da faixa considerada adequada para adultos."),
            < 30m => ("Sobrepeso", "warning",
                "Seu IMC está acima da faixa considerada adequada para adultos."),
            < 35m => ("Obesidade grau I", "warning", obesity),
            < 40m => ("Obesidade grau II", "warning", obesity),
            _ => ("Obesidade grau III", "warning", obesity)
        };
    }

    private static (string Label, string Status)? ClassifyBodyFat(decimal pct, string? sex) => sex switch
    {
        Male => pct switch
        {
            < 6m => ("Muito baixa", "warning"),
            < 14m => ("Atlética", "success"),
            < 18m => ("Boa forma", "success"),
            < 25m => ("Média", "neutral"),
            _ => ("Elevada", "warning")
        },
        Female => pct switch
        {
            < 14m => ("Muito baixa", "warning"),
            < 21m => ("Atlética", "success"),
            < 25m => ("Boa forma", "success"),
            < 32m => ("Média", "neutral"),
            _ => ("Elevada", "warning")
        },
        _ => null
    };

    private static (string Label, string Status)? ClassifyWaist(decimal cm, string? sex) => sex switch
    {
        Male => cm switch
        {
            < 94m => ("Adequada", "success"),
            < 102m => ("Risco aumentado", "warning"),
            _ => ("Risco muito aumentado", "warning")
        },
        Female => cm switch
        {
            < 80m => ("Adequada", "success"),
            < 88m => ("Risco aumentado", "warning"),
            _ => ("Risco muito aumentado", "warning")
        },
        _ => null
    };

    // ---------------------------------------------------------------
    // Auxiliares
    // ---------------------------------------------------------------

    private sealed record EvalRow(
        DateOnly Date,
        decimal WeightKg,
        decimal? BodyFatPct,
        decimal? MuscleMassKg,
        decimal? WaistCm,
        decimal? Bmi,
        int? BasalMetabolism);

    // Valor mais recente informado de uma medida (as linhas vêm da mais recente para a mais antiga)
    private static (decimal Value, DateOnly Date)? Latest(
        IEnumerable<EvalRow> rows, Func<EvalRow, decimal?> selector)
    {
        foreach (var row in rows)
        {
            var value = selector(row);
            if (value is not null)
            {
                return (value.Value, row.Date);
            }
        }

        return null;
    }

    private static List<string> GetMissingProfileFields(DateOnly? birthDate, string? sex, decimal? heightM)
    {
        var missing = new List<string>();

        if (birthDate is null) missing.Add("birthDate");
        if (string.IsNullOrWhiteSpace(sex)) missing.Add("sex");
        if (heightM is null) missing.Add("heightM");

        return missing;
    }
}
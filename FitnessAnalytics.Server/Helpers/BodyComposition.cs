using FitnessAnalytics.Server.Models;

namespace FitnessAnalytics.Server.Helpers;

internal sealed record EvaluationProfile(DateOnly? BirthDate, Sex? Sex, decimal? HeightM);

internal sealed record BodyComposition(decimal? FatPercent, decimal? LeanMass, decimal? FatMass, int? BasalMetabolism)
{
    public static BodyComposition Calculate(BodyEvaluation assessment, EvaluationProfile? profile)
    {
        var weight = assessment.WeightKg;
        var heightCm = profile?.HeightM * 100m;
        var age = AgeAt(profile?.BirthDate, assessment.Date);
        var sex = profile?.Sex;
        var fatPercent = assessment.BodyFatPct;
        var leanMass = assessment.LeanMassKg;
        var fatMass = assessment.FatMassKg;
        if (weight > 0)
        {
            var measuredFatMass = fatMass ?? (leanMass is decimal lean ? weight - lean : null);
            if (fatPercent is null && measuredFatMass is decimal measured && measured >= 0 && measured <= weight)
                fatPercent = 100 * measured / weight;

            fatPercent ??= EstimateFat(sex, heightCm, assessment.WaistCm, assessment.NeckCm, assessment.HipCm);
            leanMass ??= fatMass is decimal fat && fat <= weight ? weight - fat : weight * (1 - fatPercent / 100m);
            fatMass ??= leanMass is decimal mass && mass <= weight ? weight - mass : weight * fatPercent / 100m;
        }

        var basal = assessment.BasalMetabolism ?? EstimateBasal(sex, heightCm, age, weight, assessment.BodyType);
        return new BodyComposition(Round(fatPercent), Round(leanMass), Round(fatMass), basal);
    }

    // Equações publicadas na calculadora https://gorgonoid.com/bf/.
    private static decimal? EstimateFat(Sex? sex, decimal? height, decimal? waist, decimal? neck, decimal? hip)
    {
        if (height is not > 0 || waist is not > 0 || neck is not > 0) return null;
        var heightLog = Math.Log10((double)height.Value);
        var difference = sex == Sex.Female ? waist + hip - neck : waist - neck;
        if (difference is not > 0 || (sex == Sex.Female && hip is not > 0)) return null;
        var measureLog = Math.Log10((double)difference.Value);
        var result = sex switch
        {
            Sex.Male => 495 / (1.0324 - 0.19077 * measureLog + 0.15456 * heightLog) - 448,
            Sex.Female => 495 / (1.29579 - 0.35004 * measureLog + 0.221 * heightLog) - 450,
            _ => double.NaN
        };
        return double.IsFinite(result) ? (decimal)Math.Clamp(result, 3, 50) : null;
    }

    private static int? EstimateBasal(Sex? sex, decimal? height, int? age, decimal weight, string? bodyType)
    {
        if (height is not > 0 || age is not >= 18 || weight <= 0) return null;
        decimal? estimate = sex switch
        {
            Sex.Male => (66.5m + 14m * weight + 5m * height.Value - 6.7m * age.Value) *
                (bodyType switch { "endomorfo" => 1m, "ectomorfo" => 1.2m, _ => 1.1m }),
            Sex.Female => (665m + 9.6m * weight + 1.8m * height.Value - 4.7m * age.Value) *
                (bodyType switch { "endomorfo" => 1m, "ectomorfo" => 1.1m, _ => 1.05m }),
            _ => null
        };
        return estimate is decimal value ? (int)Math.Round(Math.Max(800m, value), MidpointRounding.AwayFromZero) : null;
    }

    private static int? AgeAt(DateOnly? birthDate, DateOnly date)
    {
        if (birthDate is not DateOnly birth || birth > date) return null;
        var age = date.Year - birth.Year;
        return birth > date.AddYears(-age) ? age - 1 : age;
    }

    private static decimal? Round(decimal? value) =>
        value is decimal number ? Math.Round(number, 2, MidpointRounding.AwayFromZero) : null;
}

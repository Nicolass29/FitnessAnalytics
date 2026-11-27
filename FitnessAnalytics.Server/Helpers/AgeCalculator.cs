namespace FitnessAnalytics.Server.Helpers;

public static class AgeCalculator
{
    public static int? FromBirthDate(DateOnly? birthDate)
    {
        if (birthDate is null)
        {
            return null;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - birthDate.Value.Year;

        // Ainda não fez aniversário este ano
        if (birthDate.Value > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
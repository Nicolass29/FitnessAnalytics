namespace FitnessAnalytics.Server.Service
{
    public interface IWorkoutSpreadsheetService
    {
        // Planilha modelo (.xlsx) com instruções e um exemplo preenchido
        byte[] BuildTemplate();
    }
}

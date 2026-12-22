using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FitnessAnalytics.Server.Services;

public static class BodyConsent
{
    // Alterações de finalidade exigem nova versão e nova autorização.
    public const string Version = "corporal-v1";
    public const string Purpose = "Autorizo o Ritmado a guardar meu peso, minhas medidas e avaliações para mostrar meu histórico e minha evolução. Quando informados, idade, sexo, altura e medidas também servem para calcular indicadores corporais e estimativas de energia exibidas para mim em Alimentação.";
    public const string RequiredMessage = "Para usar suas medidas, autorize o acompanhamento em Peso e medidas.";

    public static Task<bool> IsActiveAsync(ApiContext db, int userId, CancellationToken ct) =>
        db.BodyConsentDecisions.Where(d => d.UserId == userId).OrderByDescending(d => d.Id)
            .Select(d => d.Granted && d.Version == Version).FirstOrDefaultAsync(ct);

    // Serializa a mudança de permissão e as gravações de medidas da mesma pessoa.
    public static async Task<IDbContextTransaction?> LockAsync(ApiContext db, int userId, CancellationToken ct)
    {
        if (!db.Database.IsRelational()) return null;
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM public.users WHERE id = {userId} FOR UPDATE", ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}

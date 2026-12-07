using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Services;

// TEMPORÁRIO: sempre devolve o usuário demo configurado no appsettings.
// Quando entrar a autenticação, esta classe é substituída por uma que
// lê o usuário do token JWT. Nenhum outro código precisa mudar.
public class DevCurrentUserService : ICurrentUserService
{
    // Se o seu DbContext gerado pelo scaffold tiver outro nome, ajuste aqui.
    private readonly ApiContext _db;
    private readonly IConfiguration _configuration;

    private int? _cachedUserId;

    public DevCurrentUserService(ApiContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<int> GetUserIdAsync(CancellationToken ct)
    {
        if (_cachedUserId is not null)
        {
            return _cachedUserId.Value;
        }

        var email = _configuration["DevUser:Email"]
            ?? throw new InvalidOperationException(
                "Configuração 'DevUser:Email' não encontrada no appsettings.");

        var lowered = email.Trim().ToLowerInvariant();

        var userId = await _db.Users
            .Where(u => u.Email.ToLower() == lowered)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(ct);

        _cachedUserId = userId
            ?? throw new InvalidOperationException(
                $"Usuário de desenvolvimento '{email}' não existe no banco. " +
                "Execute a aplicação com --init-dev-db.");

        return _cachedUserId.Value;
    }
}

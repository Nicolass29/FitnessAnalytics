using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Dtos.Users;
using FitnessAnalytics.Server.Exceptions;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessAnalytics.Server.Services;

public class UserService : IUserService
{
    // Se o seu DbContext gerado pelo scaffold tiver outro nome, ajuste aqui.
    private readonly ApiContext _db;
    private readonly ICurrentUserService _currentUser;

    public UserService(ApiContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<UserResponse> GetProfileAsync(CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        return ToResponse(user);
    }

    public async Task<UserResponse> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct)
    {
        var userId = await _currentUser.GetUserIdAsync(ct);

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        user.Name = request.Name.Trim();
        user.BirthDate = request.BirthDate;
        user.Sex = NormalizeSex(request.Sex);
        user.HeightM = request.HeightM;

        await _db.SaveChangesAsync(ct);

        return ToResponse(user);
    }

    // ---------------------------------------------------------------
    // Métodos auxiliares
    // ---------------------------------------------------------------

    private static Sex? NormalizeSex(string? sex)
    {
        if (string.IsNullOrWhiteSpace(sex))
        {
            return null;
        }

        return Enum.TryParse<Sex>(sex.Trim(), ignoreCase: true, out var normalizedSex)
            ? normalizedSex
            : null;
    }

    // Converte a entidade do banco no DTO que a API devolve
    private static UserResponse ToResponse(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email!,
        BirthDate = user.BirthDate,
        Age = CalculateAge(user.BirthDate),
        Sex = user.Sex?.ToString().ToLowerInvariant(),
        HeightM = user.HeightM,
        ProfileComplete = User.HasRequiredProfile(user.BirthDate, user.Sex, user.HeightM, DateOnly.FromDateTime(DateTime.Today)),
        CreatedAt = user.CreatedAt
    };

    private static int? CalculateAge(DateOnly? birthDate)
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

using FitnessAnalytics.Server.Dtos.Users;

namespace FitnessAnalytics.Server.Services;

public interface IUserService
{
    // Perfil do usuário atual
    Task<UserResponse> GetProfileAsync(CancellationToken ct);

    // Atualiza o perfil do usuário atual
    Task<UserResponse> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct);
}
using FitnessAnalytics.Server.Dtos.WorkoutSessions;
using FitnessAnalytics.Server.Dtos.WorkoutSessions.Adherence;

namespace FitnessAnalytics.Server.Services;

public interface IWorkoutSessionService
{
    Task<WorkoutSessionResponse> CreateAsync(
        WorkoutSessionRequest request,
        CancellationToken ct);
    Task<WorkoutScheduleResponse> GetScheduleAsync(CancellationToken ct);
    Task<WorkoutAdherenceResponse> GetAdherenceAsync(
      DateOnly startDate,
      DateOnly endDate,
      CancellationToken ct);
}

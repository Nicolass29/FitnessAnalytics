namespace FitnessAnalytics.Server.Dtos.WorkoutSessions;

public sealed record WorkoutScheduleItem(int Id, string Name, bool IsCompleted);

public sealed record WorkoutScheduleResponse(
    DateOnly Date,
    int? AvailableWorkoutId,
    string? RecordedWorkoutName,
    bool IsDayCompleted,
    IReadOnlyList<WorkoutScheduleItem> Workouts,
    IReadOnlyList<SetLogRequest> SavedSets);

namespace FitnessAnalytics.Server.Services;

internal sealed record WorkoutPlanEntry(int Id, string Name);

internal sealed record RecordedWorkout(
    int Id,
    int WorkoutId,
    string Name,
    DateOnly Date,
    DateTime? FinishedAt,
    bool IsCompleted,
    int PlannedSets,
    int CompletedSets);

internal sealed class WorkoutSchedule
{
    private static readonly TimeZoneInfo WorkoutTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateOnly TodayDate() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, WorkoutTimeZone));

    public RecordedWorkout? Today { get; }
    public WorkoutPlanEntry? Available { get; }
    public IReadOnlySet<int> CompletedIds { get; }

    public WorkoutSchedule(IReadOnlyList<WorkoutPlanEntry> plan, IEnumerable<RecordedWorkout> history, DateOnly date)
    {
        var planIds = plan.Select(workout => workout.Id).ToHashSet();
        var completedIds = new HashSet<int>();
        foreach (var day in SelectDailyRecords(history))
        {
            if (day.Date > date) break;
            if (day.Date == date) Today = day;
            if (!day.IsCompleted || !planIds.Contains(day.WorkoutId)) continue;

            if (completedIds.Count == plan.Count) completedIds.Clear();
            completedIds.Add(day.WorkoutId);
        }

        if (Today?.IsCompleted != true)
        {
            if (completedIds.Count == plan.Count) completedIds.Clear();
            Available = Today is { } partial
                ? plan.FirstOrDefault(workout => workout.Id == partial.WorkoutId)
                : plan.FirstOrDefault(workout => !completedIds.Contains(workout.Id));
        }

        CompletedIds = completedIds;
    }

    public static IEnumerable<RecordedWorkout> SelectDailyRecords(IEnumerable<RecordedWorkout> history) =>
        history.GroupBy(session => session.Date)
            .OrderBy(day => day.Key)
            .Select(day => day.OrderByDescending(session => session.IsCompleted)
                .ThenBy(session => session.FinishedAt)
                .ThenBy(session => session.Id)
                .First());
}

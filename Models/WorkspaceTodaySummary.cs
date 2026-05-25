namespace Zeno.Models;

public sealed class WorkspaceTodaySummary
{
    public int OpenTasksCount { get; init; }
    public int TodayTasksCount { get; init; }
    public int TodayEventsCount { get; init; }
    public CalendarEventItem? NextEvent { get; init; }
    public int HabitsCount { get; init; }
    public int CompletedHabitsToday { get; init; }
    public int FocusMinutesToday { get; init; }
    public TodoTaskItem? ActiveFocusTask { get; init; }
}

using Zeno.Models;

namespace Zeno.Services;

public static class WorkspaceTodaySummaryBuilder
{
    public static WorkspaceTodaySummary Build(WorkspaceData data, DateTime? now = null)
    {
        var referenceNow = now ?? DateTime.Now;
        var today = referenceNow.Date;
        var openTasks = data.Todos.Where(task => !task.Done).ToList();
        var todayTasksCount = openTasks.Count(task => task.DueDate?.Date == today);
        var todayEventsCount = data.Events.Count(item => item.Start.Date == today || (item.IsAllDay && item.Start.Date <= today && item.End.Date > today));
        var nextEvent = data.Events
            .Where(item => item.Start >= referenceNow)
            .OrderBy(item => item.Start)
            .FirstOrDefault();
        var completedHabitsToday = data.Habits.Count(habit => HabitTrackingHelper.IsCompletedOnDate(habit, today));
        var focusMinutesToday = data.FocusSessions
            .Where(session => FocusSessionTimeline.GetRecordedAt(session).Date == today)
            .Sum(session => session.DurationMinutes);
        var activeFocusTask = data.Todos.FirstOrDefault(task => task.Id == data.ActiveFocusTaskId && !task.Done);

        return new WorkspaceTodaySummary
        {
            OpenTasksCount = openTasks.Count,
            TodayTasksCount = todayTasksCount,
            TodayEventsCount = todayEventsCount,
            NextEvent = nextEvent,
            HabitsCount = data.Habits.Count,
            CompletedHabitsToday = completedHabitsToday,
            FocusMinutesToday = focusMinutesToday,
            ActiveFocusTask = activeFocusTask
        };
    }
}

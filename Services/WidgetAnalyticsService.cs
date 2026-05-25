using Zeno.Models;

namespace Zeno.Services;

public static class WidgetAnalyticsService
{
    public static DateTime StartOfWeek(DateTime date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-diff).Date;
    }

    public static int[] BuildLast7Days(DateTime today, Func<DateTime, int> selector)
    {
        var start = today.Date.AddDays(-6);
        return Enumerable.Range(0, 7).Select(i => selector(start.AddDays(i))).ToArray();
    }

    public static int[] BuildTaskCompletions(WorkspaceData data, DateTime today)
        => BuildLast7Days(today, day => data.Todos.Count(x => x.Done && x.CreatedAt.Date <= day.Date && (x.DueDate?.Date == day.Date || x.CreatedAt.Date == day.Date)));

    public static int[] BuildFocusMinutes(WorkspaceData data, DateTime today)
        => BuildLast7Days(today, day => data.FocusSessions.Where(x => FocusSessionTimeline.GetRecordedAt(x).Date == day.Date).Sum(x => x.DurationMinutes));

    public static int[] BuildBudgetTotals(WorkspaceData data, DateTime today)
        => BuildLast7Days(today, day => (int)data.BudgetEntries.Where(x => !x.IsIncome && x.Date.Date == day.Date).Sum(x => x.Amount));

    public static int[] BuildWaterTrend(WorkspaceData data, DateTime today)
        => BuildLast7Days(today, day => data.Meals.Where(x => x.Date.Date == day.Date).Sum(x => x.WaterMl));

    public static int[] BuildActivityMinutes(WorkspaceData data, DateTime today)
        => BuildLast7Days(today, day => data.Activities.Where(x => x.Date.Date == day.Date).Sum(x => x.Minutes));

    public static int[] BuildMoodTrend(WorkspaceData data, DateTime today)
        => BuildLast7Days(today, day => (int)Math.Round(data.MoodEntries.Where(x => x.Date.Date == day.Date).Select(x => x.Mood * 20d).DefaultIfEmpty(0d).Average()));
}

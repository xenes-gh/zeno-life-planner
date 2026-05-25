using System.Globalization;
using Zeno.Models;

namespace Zeno.Services;

public static class HabitTrackingHelper
{
    public static bool NormalizeInPlace(HabitItem habit, DateTime? referenceDate = null)
    {
        var changed = false;
        var weekStart = GetWeekStart((referenceDate ?? DateTime.Today).Date);
        var completed = BuildCompletedDateSet(habit, weekStart);
        var orderedDates = completed.OrderBy(x => x, StringComparer.Ordinal).ToList();

        if (habit.CompletedDates is null || !orderedDates.SequenceEqual(habit.CompletedDates, StringComparer.Ordinal))
        {
            habit.CompletedDates = orderedDates;
            changed = true;
        }

        if (habit.Days is null || habit.Days.Length != 7 || habit.Days.Any(static x => x))
        {
            habit.Days = new bool[7];
            changed = true;
        }

        return changed;
    }

    public static bool IsCompletedOnDate(HabitItem habit, DateTime date)
    {
        NormalizeInPlace(habit, date);
        return GetCompletedDateKeys(habit).Contains(ToDateKey(date.Date));
    }

    public static void SetCompletedOnDate(HabitItem habit, DateTime date, bool isCompleted)
    {
        NormalizeInPlace(habit, date);
        var completed = GetCompletedDateKeys(habit);
        var key = ToDateKey(date.Date);

        if (isCompleted)
            completed.Add(key);
        else
            completed.Remove(key);

        habit.CompletedDates = completed.OrderBy(x => x, StringComparer.Ordinal).ToList();
        habit.Days = new bool[7];
    }

    public static void ToggleCompletedOnDate(HabitItem habit, DateTime date)
        => SetCompletedOnDate(habit, date, !IsCompletedOnDate(habit, date));

    public static int CountCompletedForWeek(HabitItem habit, DateTime? referenceDate = null)
    {
        NormalizeInPlace(habit, referenceDate);
        var weekStart = GetWeekStart((referenceDate ?? DateTime.Today).Date);
        var completed = GetCompletedDateKeys(habit);
        return Enumerable.Range(0, 7).Count(dayIndex => completed.Contains(ToDateKey(weekStart.AddDays(dayIndex))));
    }

    public static int CountCompletedForMonth(HabitItem habit, DateTime month)
        => EnumerateCompletedDates(habit).Count(x => x.Year == month.Year && x.Month == month.Month);

    public static int CountCompletedOverall(HabitItem habit, DateTime? referenceDate = null)
    {
        NormalizeInPlace(habit, referenceDate);
        return GetCompletedDateKeys(habit).Count;
    }

    public static DateTime? GetLatestCompletedDate(HabitItem habit, DateTime? upTo = null)
    {
        var maxDate = (upTo ?? DateTime.Today).Date;
        return EnumerateCompletedDates(habit)
            .Where(x => x.Date <= maxDate)
            .OrderByDescending(x => x)
            .Cast<DateTime?>()
            .FirstOrDefault();
    }

    public static HashSet<string> GetCompletedDateKeys(HabitItem habit, DateTime? referenceDate = null)
    {
        NormalizeInPlace(habit, referenceDate);
        return (habit.CompletedDates ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToHashSet(StringComparer.Ordinal);
    }

    public static IEnumerable<DateTime> EnumerateCompletedDates(HabitItem habit, DateTime? referenceDate = null)
    {
        NormalizeInPlace(habit, referenceDate);

        foreach (var value in habit.CompletedDates ?? [])
        {
            if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                yield return date.Date;
        }
    }

    public static DateTime GetWeekStart(DateTime date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-offset).Date;
    }

    public static string ToDateKey(DateTime date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static HashSet<string> BuildCompletedDateSet(HabitItem habit, DateTime weekStart)
    {
        var completed = (habit.CompletedDates ?? [])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToHashSet(StringComparer.Ordinal);

        if (habit.Days is null)
            return completed;

        for (var dayIndex = 0; dayIndex < Math.Min(7, habit.Days.Length); dayIndex++)
        {
            if (habit.Days[dayIndex])
                completed.Add(ToDateKey(weekStart.AddDays(dayIndex)));
        }

        return completed;
    }
}

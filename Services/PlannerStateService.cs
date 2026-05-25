using Zeno.Models;

namespace Zeno.Services;

public sealed record FocusTimerCompletionNotice(string WorkspaceId, string Mode, int DurationMinutes, string NextSessionKind, int NextSessionMinutes);

public sealed class PlannerStateService : IDisposable
{
    private const int DefaultFocusMinutes = 15;
    private const int DefaultBreakMinutes = 5;

    private static readonly StringComparer WorkspaceKeyComparer = StringComparer.OrdinalIgnoreCase;
    private readonly Dictionary<string, WorkspaceData> _workspaceData = new(WorkspaceKeyComparer);
    private readonly Dictionary<string, System.Threading.Timer> _timers = new();
    private readonly object _lock = new();

    public event Action? Changed;
    public event Action<FocusTimerCompletionNotice>? TimerSessionCompleted;

    public WorkspaceData GetWorkspaceData(string workspaceId)
    {
        if (!_workspaceData.TryGetValue(workspaceId, out var data))
        {
            data = new WorkspaceData();
            SeedWorkspaceData(data);
            _workspaceData[workspaceId] = data;
        }

        NotesContentHelper.NormalizeWorkspaceNotes(data);
        return data;
    }


    private static void SeedWorkspaceData(WorkspaceData data)
    {
        if (data.Todos.Count == 0)
        {
            data.Todos.AddRange(
            [
                new TodoTaskItem { Text = "Подготовить блок защиты", Priority = "Высокий", DueDate = DateTime.Today, Tags = ["диплом"] },
                new TodoTaskItem { Text = "Собрать финальный архив", Priority = "Средний", DueDate = DateTime.Today.AddDays(1), Tags = ["релиз"] },
                new TodoTaskItem { Text = "Прогнать финальное демо", Priority = "Высокий", DueDate = DateTime.Today.AddDays(2), Tags = ["demo"] }
            ]);
        }

        if (data.Habits.Count == 0)
        {
            data.Habits.AddRange(
            [
                new HabitItem { Name = "Вода", TargetPerWeek = 6, CompletedDates = [DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), DateTime.Today.ToString("yyyy-MM-dd")] },
                new HabitItem { Name = "Учёба 30 минут", TargetPerWeek = 5, CompletedDates = [DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd"), DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd")] }
            ]);
        }

        if (data.Events.Count == 0)
        {
            data.Events.AddRange(
            [
                new CalendarEventItem { Title = "Созвон по дипломному проекту", Start = DateTime.Today.AddHours(11), End = DateTime.Today.AddHours(12), Description = "Проверка финального состояния" },
                new CalendarEventItem { Title = "Подготовка к защите", Start = DateTime.Today.AddDays(1).AddHours(15), End = DateTime.Today.AddDays(1).AddHours(16) }
            ]);
        }

        if (data.FocusSessions.Count == 0)
        {
            data.FocusSessions.AddRange(
            [
                new FocusSessionItem { StartedAt = DateTime.Now.AddDays(-2).AddMinutes(-50), CompletedAt = DateTime.Now.AddDays(-2), DurationMinutes = 50, Mode = "Фокус", TaskTitle = "Архитектурная чистка" },
                new FocusSessionItem { StartedAt = DateTime.Now.AddDays(-1).AddMinutes(-25), CompletedAt = DateTime.Now.AddDays(-1), DurationMinutes = 25, Mode = "Фокус", TaskTitle = "Полировка интерфейса" },
                new FocusSessionItem { StartedAt = DateTime.Now.AddMinutes(-15), CompletedAt = DateTime.Now, DurationMinutes = 15, Mode = "Фокус", TaskTitle = "Финальная проверка" }
            ]);
        }

        if (data.BudgetEntries.Count == 0)
        {
            data.BudgetEntries.AddRange(
            [
                new BudgetEntryItem { Title = "Стипендия", Category = "Доход", Amount = 240m, IsIncome = true, Date = DateTime.Today.AddDays(-6) },
                new BudgetEntryItem { Title = "Кофе", Category = "Еда", Amount = 4.5m, Date = DateTime.Today.AddDays(-4) },
                new BudgetEntryItem { Title = "Транспорт", Category = "Поездки", Amount = 11m, Date = DateTime.Today.AddDays(-2) },
                new BudgetEntryItem { Title = "Подписка на дизайн", Category = "Софт", Amount = 9m, Date = DateTime.Today.AddDays(-1) }
            ]);
        }

        if (data.Projects.Count == 0)
        {
            data.Projects.AddRange(
            [
                new ProjectItem { Name = "Диплом", Progress = 82, Status = "В работе", DueDate = DateTime.Today.AddDays(5), Focus = "Тесты и презентация" },
                new ProjectItem { Name = "Портфолио", Progress = 48, Status = "План", DueDate = DateTime.Today.AddDays(14), Focus = "Обновить кейсы" },
                new ProjectItem { Name = "Практика", Progress = 65, Status = "В работе", DueDate = DateTime.Today.AddDays(8), Focus = "Закрыть задачи", IsBlocked = false }
            ]);
        }

        if (data.Meals.Count == 0)
        {
            data.Meals.AddRange(
            [
                new MealEntryItem { Title = "Овсянка и ягоды", MealType = "Завтрак", Calories = 340, Protein = 18, WaterMl = 300, Date = DateTime.Today.AddDays(-2) },
                new MealEntryItem { Title = "Рис и курица", MealType = "Обед", Calories = 620, Protein = 42, WaterMl = 450, Date = DateTime.Today.AddDays(-1) },
                new MealEntryItem { Title = "Салат и творог", MealType = "Ужин", Calories = 410, Protein = 29, WaterMl = 350, Date = DateTime.Today }
            ]);
        }

        if (data.Activities.Count == 0)
        {
            data.Activities.AddRange(
            [
                new ActivityEntryItem { Title = "Ходьба", Minutes = 40, Steps = 6200, Intensity = "Лёгкая", Date = DateTime.Today.AddDays(-2) },
                new ActivityEntryItem { Title = "Тренировка корпуса", Minutes = 35, Steps = 1800, Intensity = "Средняя", Date = DateTime.Today.AddDays(-1) },
                new ActivityEntryItem { Title = "Растяжка", Minutes = 20, Steps = 900, Intensity = "Лёгкая", Date = DateTime.Today }
            ]);
        }

        if (data.MoodEntries.Count == 0)
        {
            data.MoodEntries.AddRange(
            [
                new MoodEntryItem { Mood = 3, Energy = 3, Note = "Нормальный темп", Date = DateTime.Today.AddDays(-2) },
                new MoodEntryItem { Mood = 4, Energy = 4, Note = "Хороший рабочий день", Date = DateTime.Today.AddDays(-1) },
                new MoodEntryItem { Mood = 4, Energy = 3, Note = "Держу фокус", Date = DateTime.Today }
            ]);
        }
    }

    public void RemoveWorkspace(string workspaceId)
    {
        StopTimer(workspaceId);
        if (_workspaceData.Remove(workspaceId))
            NotifyChanged();
    }

    public void ClearDataForWidgetType(string workspaceId, string widgetType)
    {
        var data = GetWorkspaceData(workspaceId);
        var changed = false;

        switch (widgetType)
        {
            case "habit":
                changed = data.Habits.Count > 0;
                data.Habits.Clear();
                break;
            case "notes":
                changed = !string.IsNullOrWhiteSpace(data.NotesText) || data.NoteTabs.Count > 0;
                data.NotesText = string.Empty;
                data.ActiveNoteTabId = null;
                data.NoteTabs.Clear();
                NotesContentHelper.NormalizeWorkspaceNotes(data);
                break;
            case "todo":
                changed = data.Todos.Count > 0 || !string.IsNullOrWhiteSpace(data.ActiveFocusTaskId) || !string.IsNullOrWhiteSpace(data.TimerLinkedTaskId);
                data.Todos.Clear();
                data.ActiveFocusTaskId = null;
                data.TimerLinkedTaskId = null;
                data.Events.RemoveAll(x => !string.IsNullOrWhiteSpace(x.LinkedTaskId));
                break;
            case "calendar":
                changed = data.Events.Count > 0;
                foreach (var task in data.Todos)
                    task.LinkedEventId = null;
                data.Events.Clear();
                break;
            case "timer":
                changed = data.FocusSessions.Count > 0 || data.Timer.IsRunning || data.Timer.RemainingSeconds != data.Timer.SessionMinutes * 60;
                StopTimer(workspaceId);
                data.FocusSessions.Clear();
                data.Timer = new FocusTimerState();
                break;
            case "budget":
                changed = data.BudgetEntries.Count > 0;
                data.BudgetEntries.Clear();
                break;
            case "projects":
                changed = data.Projects.Count > 0;
                data.Projects.Clear();
                break;
            case "nutrition":
                changed = data.Meals.Count > 0;
                data.Meals.Clear();
                break;
            case "activity":
                changed = data.Activities.Count > 0;
                data.Activities.Clear();
                break;
            case "mood":
                changed = data.MoodEntries.Count > 0;
                data.MoodEntries.Clear();
                break;
        }

        if (changed)
            NotifyChanged();
    }

    public void SetActiveFocusTask(string workspaceId, string? taskId)
    {
        var data = GetWorkspaceData(workspaceId);
        data.ActiveFocusTaskId = string.IsNullOrWhiteSpace(taskId) ? null : taskId;
        NotifyChanged();
    }

    public void SetTimerLinkedTask(string workspaceId, string? taskId)
    {
        var data = GetWorkspaceData(workspaceId);
        data.TimerLinkedTaskId = string.IsNullOrWhiteSpace(taskId) ? null : taskId;
        NotifyChanged();
    }

    public CalendarEventItem? ScheduleTaskToCalendar(
        string workspaceId,
        string taskId,
        DateTime? selectedDate,
        bool isAllDay,
        TimeSpan? startTime,
        TimeSpan? endTime)
    {
        var data = GetWorkspaceData(workspaceId);
        var task = data.Todos.FirstOrDefault(x => x.Id == taskId);
        if (task is null)
            return null;

        var date = (selectedDate ?? task.DueDate ?? DateTime.Today).Date;
        var linkedEvent = !string.IsNullOrWhiteSpace(task.LinkedEventId)
            ? data.Events.FirstOrDefault(x => x.Id == task.LinkedEventId)
            : null;

        if (linkedEvent is null)
        {
            linkedEvent = new CalendarEventItem();
            data.Events.Add(linkedEvent);
            task.LinkedEventId = linkedEvent.Id;
        }

        linkedEvent.Title = task.Text;
        linkedEvent.Description = string.IsNullOrWhiteSpace(task.Description)
            ? "Создано из списка задач"
            : task.Description;
        linkedEvent.LinkedTaskId = task.Id;
        linkedEvent.IsAllDay = isAllDay;

        task.DueDate = date;

        if (isAllDay)
        {
            linkedEvent.Start = date;
            linkedEvent.End = date.AddDays(1);
        }
        else
        {
            var resolvedStart = startTime ?? new TimeSpan(9, 0, 0);
            var resolvedEnd = endTime is null || endTime <= resolvedStart
                ? resolvedStart.Add(TimeSpan.FromHours(1))
                : endTime.Value;

            linkedEvent.Start = date.Add(resolvedStart);
            linkedEvent.End = date.Add(resolvedEnd);
        }

        NotifyChanged();
        return linkedEvent;
    }

    public void UnscheduleTaskFromCalendar(string workspaceId, string taskId)
    {
        var data = GetWorkspaceData(workspaceId);
        var task = data.Todos.FirstOrDefault(x => x.Id == taskId);
        if (task is null)
            return;

        if (!string.IsNullOrWhiteSpace(task.LinkedEventId))
        {
            var linkedEvent = data.Events.FirstOrDefault(x => x.Id == task.LinkedEventId);
            if (linkedEvent is not null)
                data.Events.Remove(linkedEvent);
        }

        task.LinkedEventId = null;
        NotifyChanged();
    }

    public void RemoveEventAndDetachTask(string workspaceId, string eventId)
    {
        var data = GetWorkspaceData(workspaceId);
        var calendarEvent = data.Events.FirstOrDefault(x => x.Id == eventId);
        if (calendarEvent is null)
            return;

        if (!string.IsNullOrWhiteSpace(calendarEvent.LinkedTaskId))
        {
            var task = data.Todos.FirstOrDefault(x => x.Id == calendarEvent.LinkedTaskId);
            if (task is not null)
                task.LinkedEventId = null;
        }

        data.Events.Remove(calendarEvent);
        NotifyChanged();
    }

    public void RemoveTaskAndDetachLinks(string workspaceId, string taskId)
    {
        var data = GetWorkspaceData(workspaceId);
        var task = data.Todos.FirstOrDefault(x => x.Id == taskId);
        if (task is null)
            return;

        if (!string.IsNullOrWhiteSpace(task.LinkedEventId))
        {
            var linkedEvent = data.Events.FirstOrDefault(x => x.Id == task.LinkedEventId);
            if (linkedEvent is not null)
                data.Events.Remove(linkedEvent);
        }

        if (data.ActiveFocusTaskId == taskId)
            data.ActiveFocusTaskId = null;

        if (data.TimerLinkedTaskId == taskId)
            data.TimerLinkedTaskId = null;

        data.Todos.Remove(task);
        NotifyChanged();
    }

    public FocusTimerState GetTimerState(string workspaceId) => GetWorkspaceData(workspaceId).Timer;

    public void RemoveFocusSession(string workspaceId, string sessionId)
    {
        var data = GetWorkspaceData(workspaceId);
        var session = data.FocusSessions.FirstOrDefault(x => x.Id == sessionId);
        if (session is null)
            return;

        data.FocusSessions.Remove(session);
        NotifyChanged();
    }

    public void ClearFocusSessions(string workspaceId)
    {
        var data = GetWorkspaceData(workspaceId);
        if (data.FocusSessions.Count == 0)
            return;

        data.FocusSessions.Clear();
        NotifyChanged();
    }

    public void SetTimerMinutes(string workspaceId, int minutes)
    {
        var timerState = GetTimerState(workspaceId);
        if (IsTimerConfigurationLocked(timerState))
            return;

        var safeMinutes = Math.Clamp(minutes, 1, 180);

        timerState.SessionMinutes = safeMinutes;
        if (timerState.SessionKind == "break")
            timerState.BreakMinutes = safeMinutes;
        else
            timerState.FocusMinutes = safeMinutes;

        if (!timerState.IsRunning)
        {
            timerState.RemainingSeconds = safeMinutes * 60;
            timerState.LastCompletedAt = null;
            timerState.LastCompletedMode = null;
        }

        NotifyChanged();
    }

    public void SetTimerSessionKind(string workspaceId, string? sessionKind)
    {
        var timerState = GetTimerState(workspaceId);
        if (IsTimerConfigurationLocked(timerState))
            return;

        var normalizedSessionKind = string.Equals(sessionKind, "break", StringComparison.OrdinalIgnoreCase)
            ? "break"
            : "focus";

        if (string.Equals(timerState.SessionKind, normalizedSessionKind, StringComparison.OrdinalIgnoreCase))
            return;

        timerState.SessionKind = normalizedSessionKind;
        var configuredMinutes = timerState.SessionKind == "break"
            ? Math.Clamp(timerState.BreakMinutes <= 0 ? DefaultBreakMinutes : timerState.BreakMinutes, 1, 180)
            : Math.Clamp(timerState.FocusMinutes <= 0 ? DefaultFocusMinutes : timerState.FocusMinutes, 1, 180);

        timerState.SessionMinutes = configuredMinutes;
        timerState.RemainingSeconds = configuredMinutes * 60;
        timerState.LastCompletedAt = null;
        timerState.LastCompletedMode = null;

        NotifyChanged();
    }

    public void SetDailyFocusGoal(string workspaceId, int sessions)
    {
        var timerState = GetTimerState(workspaceId);
        timerState.DailyGoalSessions = Math.Clamp(sessions, 1, 12);
        NotifyChanged();
    }

    public void ResetTimer(string workspaceId)
    {
        StopTimer(workspaceId);
        var timerState = GetTimerState(workspaceId);
        timerState.SessionMinutes = timerState.SessionKind == "break"
            ? Math.Clamp(timerState.BreakMinutes, 1, 180)
            : Math.Clamp(timerState.FocusMinutes, 1, 180);
        timerState.RemainingSeconds = timerState.SessionMinutes * 60;
        timerState.LastCompletedAt = null;
        timerState.LastCompletedMode = null;
        NotifyChanged();
    }

    public void ToggleTimer(string workspaceId)
    {
        var timerState = GetTimerState(workspaceId);
        if (timerState.IsRunning)
        {
            StopTimer(workspaceId);
            NotifyChanged();
            return;
        }

        StartTimer(workspaceId);
        NotifyChanged();
    }

    private static bool IsTimerConfigurationLocked(FocusTimerState timerState)
        => timerState.IsRunning || timerState.RemainingSeconds != Math.Max(1, timerState.SessionMinutes) * 60;

    private void StartTimer(string workspaceId)
    {
        var timerState = GetTimerState(workspaceId);
        StopTimer(workspaceId);
        timerState.IsRunning = true;
        _timers[workspaceId] = new System.Threading.Timer(_ => TickTimer(workspaceId), null, 1000, 1000);
    }

    private void TickTimer(string workspaceId)
    {
        lock (_lock)
        {
            if (!_workspaceData.TryGetValue(workspaceId, out var data))
                return;

            var timerState = data.Timer;
            if (!timerState.IsRunning)
                return;

            if (timerState.RemainingSeconds > 0)
            {
                timerState.RemainingSeconds--;
                NotifyChanged();
                return;
            }

            StopTimer(workspaceId, notify: false);

            var completedAt = DateTime.Now;
            var wasBreak = timerState.SessionKind == "break";
            var task = wasBreak
                ? null
                : data.Todos.FirstOrDefault(x => x.Id == data.TimerLinkedTaskId && !x.Done);
            var startedAt = completedAt.AddMinutes(-Math.Max(1, timerState.SessionMinutes));

            data.FocusSessions.Add(new FocusSessionItem
            {
                StartedAt = startedAt,
                CompletedAt = completedAt,
                DurationMinutes = timerState.SessionMinutes,
                Mode = wasBreak ? "Перерыв" : "Фокус",
                TaskId = task?.Id,
                TaskTitle = task?.Text
            });

            timerState.LastCompletedAt = completedAt;
            timerState.LastCompletedMode = wasBreak ? "Перерыв" : "Фокус";
            timerState.SessionKind = wasBreak ? "focus" : "break";
            var nextMinutes = timerState.SessionKind == "break"
                ? Math.Clamp(timerState.BreakMinutes <= 0 ? DefaultBreakMinutes : timerState.BreakMinutes, 1, 180)
                : Math.Clamp(timerState.FocusMinutes <= 0 ? DefaultFocusMinutes : timerState.FocusMinutes, 1, 180);
            timerState.SessionMinutes = nextMinutes;
            timerState.RemainingSeconds = nextMinutes * 60;

            var completionNotice = new FocusTimerCompletionNotice(
                workspaceId,
                wasBreak ? "Перерыв" : "Фокус",
                data.FocusSessions[^1].DurationMinutes,
                timerState.SessionKind,
                timerState.SessionMinutes);

            NotifyChanged();
            TimerSessionCompleted?.Invoke(completionNotice);
        }
    }

    private void StopTimer(string workspaceId, bool notify = false)
    {
        if (_timers.Remove(workspaceId, out var timer))
        {
            timer.Dispose();
        }

        if (_workspaceData.TryGetValue(workspaceId, out var data))
            data.Timer.IsRunning = false;

        if (notify)
            NotifyChanged();
    }


    public Dictionary<string, WorkspaceDataSnapshot> ExportSnapshot()
    {
        var result = new Dictionary<string, WorkspaceDataSnapshot>(WorkspaceKeyComparer);

        foreach (var (workspaceId, data) in _workspaceData)
        {
            result[workspaceId] = new WorkspaceDataSnapshot
            {
                Todos = data.Todos.Select(CloneTodo).ToList(),
                Habits = data.Habits.Select(CloneHabit).ToList(),
                Events = data.Events.Select(CloneEvent).ToList(),
                FocusSessions = data.FocusSessions.Select(CloneFocusSession).ToList(),
                BudgetEntries = data.BudgetEntries.Select(CloneBudgetEntry).ToList(),
                Projects = data.Projects.Select(CloneProject).ToList(),
                Meals = data.Meals.Select(CloneMeal).ToList(),
                Activities = data.Activities.Select(CloneActivity).ToList(),
                MoodEntries = data.MoodEntries.Select(CloneMood).ToList(),
                Timer = new FocusTimerState
                {
                    RemainingSeconds = data.Timer.RemainingSeconds,
                    SessionMinutes = data.Timer.SessionMinutes,
                    FocusMinutes = data.Timer.FocusMinutes,
                    BreakMinutes = data.Timer.BreakMinutes,
                    SessionKind = data.Timer.SessionKind,
                    DailyGoalSessions = data.Timer.DailyGoalSessions,
                    LastCompletedAt = data.Timer.LastCompletedAt,
                    LastCompletedMode = data.Timer.LastCompletedMode,
                    IsRunning = false
                },
                NotesText = data.NotesText,
                NoteTabs = data.NoteTabs.Select(CloneNoteTab).ToList(),
                ActiveNoteTabId = data.ActiveNoteTabId,
                ActiveFocusTaskId = data.ActiveFocusTaskId,
                TimerLinkedTaskId = data.TimerLinkedTaskId
            };
        }

        return result;
    }

    public void ImportSnapshot(Dictionary<string, WorkspaceDataSnapshot>? snapshot)
    {
        foreach (var workspaceId in _timers.Keys.ToList())
            StopTimer(workspaceId);

        _workspaceData.Clear();

        if (snapshot is null)
        {
            NotifyChanged();
            return;
        }

        foreach (var (workspaceId, source) in snapshot)
        {
            var data = new WorkspaceData
            {
                NotesText = source.NotesText ?? string.Empty,
                ActiveNoteTabId = source.ActiveNoteTabId,
                ActiveFocusTaskId = source.ActiveFocusTaskId,
                TimerLinkedTaskId = source.TimerLinkedTaskId
            };

            data.NoteTabs.AddRange((source.NoteTabs ?? []).Select(CloneNoteTab));
            NotesContentHelper.NormalizeWorkspaceNotes(data);

            data.Todos.AddRange((source.Todos ?? []).Select(CloneTodo));
            data.Habits.AddRange((source.Habits ?? []).Select(CloneHabit));
            data.Events.AddRange((source.Events ?? []).Select(CloneEvent));
            data.FocusSessions.AddRange((source.FocusSessions ?? []).Select(CloneFocusSession));
            data.BudgetEntries.AddRange((source.BudgetEntries ?? []).Select(CloneBudgetEntry));
            data.Projects.AddRange((source.Projects ?? []).Select(CloneProject));
            data.Meals.AddRange((source.Meals ?? []).Select(CloneMeal));
            data.Activities.AddRange((source.Activities ?? []).Select(CloneActivity));
            data.MoodEntries.AddRange((source.MoodEntries ?? []).Select(CloneMood));
            if (source.Timer is null)
            {
                data.Timer = new FocusTimerState();
            }
            else
            {
                var focusMinutes = source.Timer.FocusMinutes <= 0 ? (source.Timer.SessionMinutes <= 0 ? DefaultFocusMinutes : source.Timer.SessionMinutes) : source.Timer.FocusMinutes;
                var breakMinutes = source.Timer.BreakMinutes <= 0 ? DefaultBreakMinutes : source.Timer.BreakMinutes;
                var sessionKind = string.Equals(source.Timer.SessionKind, "break", StringComparison.OrdinalIgnoreCase) ? "break" : "focus";
                var sessionMinutes = source.Timer.SessionMinutes <= 0
                    ? (sessionKind == "break" ? breakMinutes : focusMinutes)
                    : source.Timer.SessionMinutes;

                data.Timer = new FocusTimerState
                {
                    RemainingSeconds = source.Timer.RemainingSeconds > 0 ? source.Timer.RemainingSeconds : sessionMinutes * 60,
                    SessionMinutes = Math.Clamp(sessionMinutes, 1, 180),
                    FocusMinutes = Math.Clamp(focusMinutes, 1, 180),
                    BreakMinutes = Math.Clamp(breakMinutes, 1, 180),
                    SessionKind = sessionKind,
                    DailyGoalSessions = Math.Clamp(source.Timer.DailyGoalSessions <= 0 ? 4 : source.Timer.DailyGoalSessions, 1, 12),
                    LastCompletedAt = source.Timer.LastCompletedAt,
                    LastCompletedMode = source.Timer.LastCompletedMode,
                    IsRunning = false
                };
            }

            _workspaceData[workspaceId] = data;
        }

        NotifyChanged();
    }

    private static TodoTaskItem CloneTodo(TodoTaskItem source)
        => new()
        {
            Id = source.Id,
            Text = source.Text,
            Description = source.Description,
            Priority = source.Priority,
            DueDate = source.DueDate,
            Done = source.Done,
            Status = source.Status,
            CreatedAt = source.CreatedAt,
            LinkedEventId = source.LinkedEventId,
            Tags = [.. source.Tags],
            Subtasks = source.Subtasks.Select(CloneSubtask).ToList()
        };

    private static TodoSubtaskItem CloneSubtask(TodoSubtaskItem source)
        => new()
        {
            Id = source.Id,
            Text = source.Text,
            Done = source.Done
        };

    private static WorkspaceNoteTab CloneNoteTab(WorkspaceNoteTab source)
        => new()
        {
            Id = source.Id,
            Title = string.IsNullOrWhiteSpace(source.Title) ? "Заметка" : source.Title,
            HtmlContent = NotesContentHelper.NormalizeHtml(source.HtmlContent),
            UpdatedAt = source.UpdatedAt
        };

    private static HabitItem CloneHabit(HabitItem source)
    {
        var clone = new HabitItem
        {
            Id = source.Id,
            Name = source.Name,
            TargetPerWeek = source.TargetPerWeek,
            Days = source.Days is { Length: > 0 } ? [.. source.Days] : new bool[7],
            CompletedDates = [.. (source.CompletedDates ?? [])]
        };

        HabitTrackingHelper.NormalizeInPlace(clone);
        return clone;
    }

    private static CalendarEventItem CloneEvent(CalendarEventItem source)
        => new()
        {
            Id = source.Id,
            Title = source.Title,
            Start = source.Start,
            End = source.End,
            IsAllDay = source.IsAllDay,
            Description = source.Description,
            LinkedTaskId = source.LinkedTaskId
        };

    private static FocusSessionItem CloneFocusSession(FocusSessionItem source)
        => new()
        {
            Id = source.Id,
            StartedAt = source.StartedAt,
            CompletedAt = source.CompletedAt,
            DurationMinutes = source.DurationMinutes,
            Mode = source.Mode,
            TaskId = source.TaskId,
            TaskTitle = source.TaskTitle
        };


    private static BudgetEntryItem CloneBudgetEntry(BudgetEntryItem source)
        => new()
        {
            Id = source.Id,
            Title = source.Title,
            Category = source.Category,
            Amount = source.Amount,
            IsIncome = source.IsIncome,
            Date = source.Date
        };

    private static ProjectItem CloneProject(ProjectItem source)
        => new()
        {
            Id = source.Id,
            Name = source.Name,
            Status = source.Status,
            Progress = source.Progress,
            DueDate = source.DueDate,
            IsBlocked = source.IsBlocked,
            Focus = source.Focus
        };

    private static MealEntryItem CloneMeal(MealEntryItem source)
        => new()
        {
            Id = source.Id,
            Title = source.Title,
            MealType = source.MealType,
            Calories = source.Calories,
            Protein = source.Protein,
            WaterMl = source.WaterMl,
            Date = source.Date
        };

    private static ActivityEntryItem CloneActivity(ActivityEntryItem source)
        => new()
        {
            Id = source.Id,
            Title = source.Title,
            Minutes = source.Minutes,
            Steps = source.Steps,
            Intensity = source.Intensity,
            Date = source.Date
        };

    private static MoodEntryItem CloneMood(MoodEntryItem source)
        => new()
        {
            Id = source.Id,
            Mood = source.Mood,
            Energy = source.Energy,
            Note = source.Note,
            Date = source.Date
        };

    public void NotifyChanged() => Changed?.Invoke();

    public void Dispose()
    {
        foreach (var timer in _timers.Values)
            timer.Dispose();
        _timers.Clear();
    }
}

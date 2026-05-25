namespace Zeno.Models;

public sealed class WorkspaceData
{
    public List<TodoTaskItem> Todos { get; } = [];
    public List<HabitItem> Habits { get; } = [];
    public List<CalendarEventItem> Events { get; } = [];
    public List<FocusSessionItem> FocusSessions { get; } = [];
    public List<BudgetEntryItem> BudgetEntries { get; } = [];
    public List<ProjectItem> Projects { get; } = [];
    public List<MealEntryItem> Meals { get; } = [];
    public List<ActivityEntryItem> Activities { get; } = [];
    public List<MoodEntryItem> MoodEntries { get; } = [];
    public FocusTimerState Timer { get; set; } = new();
    public string NotesText { get; set; } = string.Empty;
    public List<WorkspaceNoteTab> NoteTabs { get; } = [];
    public string? ActiveNoteTabId { get; set; }
    public string? ActiveFocusTaskId { get; set; }
    public string? TimerLinkedTaskId { get; set; }
}

public sealed class WorkspaceNoteTab
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "Заметка 1";
    public string HtmlContent { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class TodoTaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Text { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Средний";
    public DateTime? DueDate { get; set; }
    public bool Done { get; set; }
    public string Status { get; set; } = "todo";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? LinkedEventId { get; set; }
    public List<string> Tags { get; set; } = [];
    public List<TodoSubtaskItem> Subtasks { get; set; } = [];
}

public sealed class TodoSubtaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Text { get; set; } = string.Empty;
    public bool Done { get; set; }
}

public sealed class HabitItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public int TargetPerWeek { get; set; } = 5;
    public List<string> CompletedDates { get; set; } = [];
    public bool[] Days { get; set; } = new bool[7];
}

public sealed class CalendarEventItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool IsAllDay { get; set; }
    public string? Description { get; set; }
    public string? LinkedTaskId { get; set; }
}

public sealed class FocusSessionItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime StartedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Mode { get; set; } = "Фокус";
    public string? TaskId { get; set; }
    public string? TaskTitle { get; set; }
}

public sealed class FocusTimerState
{
    public int RemainingSeconds { get; set; } = 15 * 60;
    public int SessionMinutes { get; set; } = 15;
    public int FocusMinutes { get; set; } = 15;
    public int BreakMinutes { get; set; } = 5;
    public string SessionKind { get; set; } = "focus";
    public int DailyGoalSessions { get; set; } = 4;
    public DateTime? LastCompletedAt { get; set; }
    public string? LastCompletedMode { get; set; }
    public bool IsRunning { get; set; }
}

public sealed class BudgetEntryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = "Прочее";
    public decimal Amount { get; set; }
    public bool IsIncome { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
}

public sealed class ProjectItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "В работе";
    public int Progress { get; set; }
    public DateTime? DueDate { get; set; }
    public bool IsBlocked { get; set; }
    public string Focus { get; set; } = string.Empty;
}

public sealed class MealEntryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string MealType { get; set; } = "Обед";
    public int Calories { get; set; }
    public int Protein { get; set; }
    public int WaterMl { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
}

public sealed class ActivityEntryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public int Minutes { get; set; }
    public int Steps { get; set; }
    public string Intensity { get; set; } = "Средняя";
    public DateTime Date { get; set; } = DateTime.Today;
}

public sealed class MoodEntryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public int Mood { get; set; } = 3;
    public int Energy { get; set; } = 3;
    public string Note { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.Today;
}

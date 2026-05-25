namespace Zeno.Models;

public sealed class WorkspacePersistenceSnapshot
{
    public List<WorkspaceInfo> Workspaces { get; set; } = [];
    public Dictionary<string, List<WidgetInstance>> WorkspaceWidgets { get; set; } = new();
    public List<WorkspaceTemplateSnapshot> UserTemplates { get; set; } = [];
    public Dictionary<string, WorkspaceDataSnapshot> WorkspaceData { get; set; } = new();
    public string CurrentWorkspaceId { get; set; } = "work";
    public bool SnapToGrid { get; set; } = true;
    public bool HideWidgetHeaders { get; set; } = true;
    public bool IsSidebarCollapsed { get; set; }
    public string ViewMode { get; set; } = "canvas";
    public bool IsDarkTheme { get; set; }
    public int ZIndexSeed { get; set; } = 10;
}

public sealed class WorkspaceTemplateSnapshot
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "#3D8CFF";
    public string Category { get; set; } = "User";
    public List<WidgetBlueprintSnapshot> Widgets { get; set; } = [];
}

public sealed class WidgetBlueprintSnapshot
{
    public string Type { get; set; } = "todo";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 320;
    public int Height { get; set; } = 240;
    public bool IsLocked { get; set; }
    public string TodoView { get; set; } = "list";
}

public sealed class WorkspaceDataSnapshot
{
    public List<TodoTaskItem> Todos { get; set; } = [];
    public List<HabitItem> Habits { get; set; } = [];
    public List<CalendarEventItem> Events { get; set; } = [];
    public List<FocusSessionItem> FocusSessions { get; set; } = [];
    public List<BudgetEntryItem> BudgetEntries { get; set; } = [];
    public List<ProjectItem> Projects { get; set; } = [];
    public List<MealEntryItem> Meals { get; set; } = [];
    public List<ActivityEntryItem> Activities { get; set; } = [];
    public List<MoodEntryItem> MoodEntries { get; set; } = [];
    public FocusTimerState Timer { get; set; } = new();
    public string NotesText { get; set; } = string.Empty;
    public List<WorkspaceNoteTab> NoteTabs { get; set; } = [];
    public string? ActiveNoteTabId { get; set; }
    public string? ActiveFocusTaskId { get; set; }
    public string? TimerLinkedTaskId { get; set; }
}

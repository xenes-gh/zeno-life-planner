using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Zeno.Models;
using Zeno.Services;

namespace Zeno.Components.Widgets;

public partial class TodoWidget : ComponentBase, IDisposable
{
    [Inject] private PlannerStateService PlannerState { get; set; } = default!;
    [Inject] private UiFeedbackService UiFeedback { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private readonly (string Id, string Title, string Description)[] KanbanColumns =
    [
        ("todo", "Нужно сделать", "Бэклог и ближайшие дела"),
        ("doing", "В работе", "То, над чем ты сейчас работаешь"),
        ("done", "Готово", "Завершённые задачи")
    ];

    [Parameter, EditorRequired] public string WorkspaceId { get; set; } = string.Empty;
    [Parameter] public string DisplayMode { get; set; } = "normal";
    [Parameter] public bool IsExpanded { get; set; }
    [Parameter] public string ViewMode { get; set; } = "list";
    [Parameter] public EventCallback<string> OnViewModeChanged { get; set; }
    [Parameter] public bool ShowTags { get; set; }
    [Parameter] public EventCallback<bool> OnShowTagsChanged { get; set; }
    [Parameter] public bool ShowFilters { get; set; }
    [Parameter] public EventCallback<bool> OnShowFiltersChanged { get; set; }

    private string newTask = string.Empty;
    private string newDescription = string.Empty;
    private string newPriority = "Средний";
    private string newDueDateText = string.Empty;
    private string newTagsText = string.Empty;
    private string newSubtasksText = string.Empty;
    private bool showComposer;

    private string searchText = string.Empty;
    private string activeFilter = "all";
    private string sortMode = "priority";
    private string? activeTag;
    private bool showControlsPanel;
    private bool controlsPanelInitialized;
    private bool? appliedShowFiltersSetting;
    private string? taskMenuId;

    private string? editingTaskId;
    private string editText = string.Empty;
    private string editDescription = string.Empty;
    private string editPriority = "Средний";
    private string editDueDateText = string.Empty;
    private string editTagsText = string.Empty;
    private string editSubtasksText = string.Empty;

    private string? scheduleTaskId;
    private string scheduleDateText = DateTime.Today.ToString("yyyy-MM-dd");
    private bool scheduleAllDay = true;
    private string scheduleStartTimeText = "09:00";
    private string scheduleEndTimeText = "10:00";
    private string? draggedTaskId;
    private string? dragOverColumnId;
    private ElementReference kanbanBoardRef;
    private DotNetObjectReference<TodoWidget>? kanbanDotNetRef;

    private WorkspaceData Data => PlannerState.GetWorkspaceData(WorkspaceId);
    private List<TodoTaskItem> Tasks => Data.Todos;
    private TodoTaskItem? ActiveFocusTask => Tasks.FirstOrDefault(x => x.Id == Data.ActiveFocusTaskId && !x.Done);
    private int DoneCount => Tasks.Count(x => x.Done);
    private int OpenCount => Tasks.Count - DoneCount;
    private int OverdueCount => Tasks.Count(x => !x.Done && x.DueDate is not null && x.DueDate.Value.Date < DateTime.Today);
    private int ScheduledCount => Tasks.Count(x => !string.IsNullOrWhiteSpace(x.LinkedEventId));
    private bool IsCompact => DisplayMode == "compact";
    private bool IsDetailed => DisplayMode == "detailed" || IsExpanded;
    private bool IsKanbanView => NormalizeViewMode(ViewMode) == "kanban";
    private bool ShouldRenderKanbanBoard => IsKanbanView && Tasks.Count != 0 && FilteredTasks.Any();
    private string ModeCssClass => IsDetailed ? "is-detailed" : IsCompact ? "is-compact" : "is-normal";
    private string HeaderTitle => IsKanbanView
        ? (IsDetailed ? "Канбан задач" : "Задачи · Канбан")
        : "Задачи";
    private string EmptyText => "Добавь первую задачу и отметь главное на день.";
    private bool ShouldShowControlsPanel => !IsCompact && showControlsPanel;
    private IEnumerable<TodoTaskItem> FilteredTasks => Tasks.Where(MatchesSearch).Where(MatchesFilter).Where(MatchesTag);
    private IEnumerable<TodoTaskItem> OrderedTasks => ApplySort(FilteredTasks)
        .ThenBy(x => x.DueDate ?? DateTime.MaxValue)
        .ThenByDescending(x => x.CreatedAt);
    private IEnumerable<TodoTaskItem> VisibleTasks => IsExpanded
        ? OrderedTasks
        : OrderedTasks.Take(IsCompact ? 4 : IsDetailed ? 14 : 8);
    private List<string> AllTags => Tasks.SelectMany(x => x.Tags).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
    private string LastCreatedLabel => Tasks.OrderByDescending(x => x.CreatedAt).FirstOrDefault()?.CreatedAt.ToString("dd.MM HH:mm") ?? "—";
    private IEnumerable<TodoTaskItem> TodayTasks => OrderedTasks.Where(IsToday).Take(5);
    private IEnumerable<TodoTaskItem> PlannedTasks => OrderedTasks.Where(x => !x.Done && !string.IsNullOrWhiteSpace(x.LinkedEventId)).Take(5);
    private IEnumerable<TodoTaskItem> FocusSuggestionTasks => OrderedTasks.Where(x => !x.Done && NormalizeStatus(x.Status) == "doing").Take(4);
    private IEnumerable<TagCountVm> TopTags => Tasks
        .SelectMany(task => task.Tags.Select(tag => tag?.Trim()))
        .Where(tag => !string.IsNullOrWhiteSpace(tag))
        .GroupBy(tag => tag!, StringComparer.OrdinalIgnoreCase)
        .Select(group => new TagCountVm(group.Key, group.Count()))
        .OrderByDescending(x => x.Count)
        .ThenBy(x => x.Tag)
        .Take(8);

    protected override void OnInitialized()
    {
        NormalizeTaskStates();
        PlannerState.Changed += HandleStateChanged;
    }

    protected override void OnParametersSet()
    {
        NormalizeTaskStates();

        if (!controlsPanelInitialized)
        {
            showControlsPanel = ShowFilters;
            controlsPanelInitialized = true;
            appliedShowFiltersSetting = ShowFilters;
        }
        else if (appliedShowFiltersSetting != ShowFilters)
        {
            showControlsPanel = ShowFilters;
            appliedShowFiltersSetting = ShowFilters;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (ShouldRenderKanbanBoard)
        {
            kanbanDotNetRef ??= DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("workspaceKanban.init", kanbanBoardRef, kanbanDotNetRef);
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    public void Dispose()
    {
        PlannerState.Changed -= HandleStateChanged;
        kanbanDotNetRef?.Dispose();
    }

    private void HandleStateChanged() => InvokeAsync(StateHasChanged);

    private void NormalizeTaskStates()
    {
        foreach (var task in Tasks)
        {
            task.Tags ??= [];
            task.Subtasks ??= [];

            if (task.Done)
            {
                task.Status = "done";
                continue;
            }

            if (string.IsNullOrWhiteSpace(task.Status) || task.Status == "done")
                task.Status = "todo";
            else if (task.Status is not ("todo" or "doing"))
                task.Status = "todo";
        }
    }

    private static bool ReadBool(object? value) => value switch
    {
        bool boolValue => boolValue,
        string textValue when bool.TryParse(textValue, out var parsed) => parsed,
        _ => false
    };

    private static int PriorityWeight(string priority) => priority switch
    {
        "Высокий" => 3,
        "Средний" => 2,
        _ => 1
    };

    private static string GetPriorityCss(string priority) => priority switch
    {
        "Высокий" => "high",
        "Средний" => "medium",
        _ => "low"
    };

    private static bool IsToday(TodoTaskItem task) => task.DueDate?.Date == DateTime.Today;

    private static bool IsOverdue(TodoTaskItem task) => !task.Done && task.DueDate is not null && task.DueDate.Value.Date < DateTime.Today;

    private bool IsActiveFocusTask(TodoTaskItem task) => task.Id == Data.ActiveFocusTaskId && !task.Done;

    private static string GetDueLabel(TodoTaskItem task)
    {
        if (task.DueDate is null)
            return "Без срока";

        if (task.DueDate.Value.Date == DateTime.Today)
            return "Сегодня";

        if (task.DueDate.Value.Date == DateTime.Today.AddDays(1))
            return "Завтра";

        return task.DueDate.Value.ToString("dd.MM");
    }

    private static string GetStatusLabel(string? status) => NormalizeStatus(status) switch
    {
        "doing" => "В работе",
        "done" => "Готово",
        _ => "Нужно сделать"
    };

    private static string NormalizeViewMode(string? viewMode)
        => viewMode == "kanban" ? "kanban" : "list";

    private static string NormalizeStatus(string? status)
        => status switch
        {
            "doing" => "doing",
            "done" => "done",
            _ => "todo"
        };

    private sealed record TagCountVm(string Tag, int Count);
}

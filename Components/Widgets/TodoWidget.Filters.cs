using Microsoft.AspNetCore.Components;
using Zeno.Models;

namespace Zeno.Components.Widgets;

public partial class TodoWidget
{

    private async Task ToggleShowTags()
    {
        ShowTags = !ShowTags;
        await OnShowTagsChanged.InvokeAsync(ShowTags);
    }

    private void ToggleTaskMenu(string taskId)
    {
        taskMenuId = taskMenuId == taskId ? null : taskId;
    }

    private async Task SetViewModeAsync(string mode)
    {
        var normalized = NormalizeViewMode(mode);
        if (OnViewModeChanged.HasDelegate)
            await OnViewModeChanged.InvokeAsync(normalized);
    }

    private void OnSearchChanged(ChangeEventArgs e)
    {
        searchText = e.Value?.ToString() ?? string.Empty;
    }

    private void OnActiveFilterChanged(string value)
    {
        activeFilter = string.IsNullOrWhiteSpace(value) ? "all" : value;
    }

    private void OnSortModeChanged(string value)
    {
        sortMode = string.IsNullOrWhiteSpace(value) ? "priority" : value;
    }

    private void SetActiveTag(string tag)
    {
        activeTag = string.Equals(activeTag, tag, StringComparison.OrdinalIgnoreCase) ? null : tag;
    }

    private void ClearTagFilter()
    {
        activeTag = null;
    }

    private bool MatchesSearch(TodoTaskItem task)
    {
        if (string.IsNullOrWhiteSpace(searchText))
            return true;

        var query = searchText.Trim();
        return task.Text.Contains(query, StringComparison.OrdinalIgnoreCase)
            || task.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
            || task.Tags.Any(x => x.Contains(query, StringComparison.OrdinalIgnoreCase))
            || task.Subtasks.Any(x => x.Text.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private bool MatchesFilter(TodoTaskItem task) => activeFilter switch
    {
        "open" => !task.Done,
        "today" => task.DueDate?.Date == DateTime.Today,
        "overdue" => IsOverdue(task),
        "scheduled" => !string.IsNullOrWhiteSpace(task.LinkedEventId),
        "focus" => IsActiveFocusTask(task),
        "done" => task.Done,
        _ => true
    };

    private bool MatchesTag(TodoTaskItem task)
    {
        if (string.IsNullOrWhiteSpace(activeTag))
            return true;

        return task.Tags.Any(x => string.Equals(x, activeTag, StringComparison.OrdinalIgnoreCase));
    }

    private IOrderedEnumerable<TodoTaskItem> ApplySort(IEnumerable<TodoTaskItem> tasks) => sortMode switch
    {
        "title" => tasks.OrderBy(x => x.Text),
        "created" => tasks.OrderByDescending(x => x.CreatedAt),
        "due" => tasks.OrderBy(x => x.DueDate ?? DateTime.MaxValue),
        _ => tasks.OrderBy(x => x.Done)
                  .ThenByDescending(x => x.Id == Data.ActiveFocusTaskId)
                  .ThenByDescending(x => PriorityWeight(x.Priority))
    };

    private IEnumerable<string> GetVisibleTags(TodoTaskItem task)
    {
        var limit = IsDetailed ? 6 : 3;
        return task.Tags.Take(limit);
    }

    private IEnumerable<TodoSubtaskItem> GetVisibleSubtasks(TodoTaskItem task)
    {
        var limit = IsDetailed ? task.Subtasks.Count : 3;
        return task.Subtasks.Take(limit);
    }

    private string GetSubtaskSummary(TodoTaskItem task)
    {
        if (task.Subtasks.Count == 0)
            return "Подзадач нет";

        var done = task.Subtasks.Count(x => x.Done);
        return $"Подзадачи: {done}/{task.Subtasks.Count}";
    }
}

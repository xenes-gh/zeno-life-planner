using Microsoft.JSInterop;
using Zeno.Models;

namespace Zeno.Components.Widgets;

public partial class TodoWidget
{
    private IEnumerable<TodoTaskItem> GetTasksForColumn(string status)
    {
        var normalized = NormalizeStatus(status);
        return OrderedTasks.Where(x => NormalizeStatus(x.Status) == normalized);
    }

    [JSInvokable]
    public Task BeginKanbanDragFromJs(string taskId)
    {
        draggedTaskId = taskId;
        return InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public Task SetKanbanDragTargetFromJs(string? columnId)
    {
        dragOverColumnId = string.IsNullOrWhiteSpace(columnId) ? null : NormalizeStatus(columnId);
        return InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public Task EndKanbanDragFromJs()
    {
        draggedTaskId = null;
        dragOverColumnId = null;
        return InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public Task HandleKanbanDropFromJs(string taskId, string targetStatus)
    {
        if (string.IsNullOrWhiteSpace(taskId))
            return Task.CompletedTask;

        SetTaskStatus(taskId, targetStatus);
        draggedTaskId = null;
        dragOverColumnId = null;
        return InvokeAsync(StateHasChanged);
    }

    private void MarkTaskDoing(string taskId)
    {
        SetTaskStatus(taskId, "doing");
    }

    private static bool CanSetTaskDoing(TodoTaskItem task)
        => !task.Done && task.Status != "doing";

    private void SetTaskStatus(string taskId, string status)
    {
        taskMenuId = null;
        var task = Tasks.FirstOrDefault(x => x.Id == taskId);
        if (task is null)
            return;

        var normalized = NormalizeStatus(status);
        task.Status = normalized;
        task.Done = normalized == "done";

        if (task.Done && Data.ActiveFocusTaskId == task.Id)
            Data.ActiveFocusTaskId = null;

        if (task.Done && Data.TimerLinkedTaskId == task.Id)
            Data.TimerLinkedTaskId = null;

        PlannerState.NotifyChanged();
    }
}

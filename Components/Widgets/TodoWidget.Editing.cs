using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Zeno.Models;

namespace Zeno.Components.Widgets;

public partial class TodoWidget
{
    private void ToggleComposer()
    {
        showComposer = !showComposer;
        if (!showComposer)
            ResetComposer();
    }

    private void HandleKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            AddTask();
    }

    private void OnDueDateChanged(ChangeEventArgs e)
    {
        newDueDateText = e.Value?.ToString() ?? string.Empty;
    }

    private void OnNewTaskChanged(string value)
    {
        newTask = value;
    }

    private void OnNewDescriptionChanged(string value)
    {
        newDescription = value;
    }

    private void OnNewPriorityChanged(string value)
    {
        newPriority = string.IsNullOrWhiteSpace(value) ? "Средний" : value;
    }

    private void OnNewTagsTextChanged(string value)
    {
        newTagsText = value;
    }

    private void OnNewSubtasksTextChanged(string value)
    {
        newSubtasksText = value;
    }

    private void AddTask()
    {
        if (string.IsNullOrWhiteSpace(newTask))
            return;

        var createdTitle = newTask.Trim();
        DateTime? dueDate = null;
        if (DateTime.TryParse(newDueDateText, out var parsedDate))
            dueDate = parsedDate.Date;

        Tasks.Add(new TodoTaskItem
        {
            Text = createdTitle,
            Description = newDescription.Trim(),
            Priority = newPriority,
            DueDate = dueDate,
            Status = "todo",
            Done = false,
            Tags = ParseTags(newTagsText),
            Subtasks = ParseSubtasks(newSubtasksText)
        });

        ResetComposer();
        showComposer = false;
        PlannerState.NotifyChanged();
        UiFeedback.ShowSuccess($"Задача «{createdTitle}» добавлена.");
    }

    private void ResetComposer()
    {
        newTask = string.Empty;
        newDescription = string.Empty;
        newPriority = "Средний";
        newDueDateText = string.Empty;
        newTagsText = string.Empty;
        newSubtasksText = string.Empty;
    }

    private void ToggleTask(string id, object? value)
    {
        var target = Tasks.FirstOrDefault(x => x.Id == id);
        if (target is null)
            return;

        var isDone = ReadBool(value);
        target.Done = isDone;
        target.Status = target.Done ? "done" : "todo";

        if (target.Subtasks.Count > 0)
        {
            foreach (var subtask in target.Subtasks)
                subtask.Done = isDone;
        }

        if (target.Done && Data.ActiveFocusTaskId == target.Id)
            Data.ActiveFocusTaskId = null;

        if (target.Done && Data.TimerLinkedTaskId == target.Id)
            Data.TimerLinkedTaskId = null;

        PlannerState.NotifyChanged();
    }

    private void ToggleSubtask(string taskId, string subtaskId, object? value)
    {
        var task = Tasks.FirstOrDefault(x => x.Id == taskId);
        var subtask = task?.Subtasks.FirstOrDefault(x => x.Id == subtaskId);
        if (subtask is null)
            return;

        subtask.Done = ReadBool(value);
        PlannerState.NotifyChanged();
    }

    private Task ToggleSubtaskAsync(string taskId, string subtaskId, object? value)
    {
        ToggleSubtask(taskId, subtaskId, value);
        return Task.CompletedTask;
    }

    private async Task RemoveTask(string id)
    {
        var task = Tasks.FirstOrDefault(x => x.Id == id);
        if (task is null)
            return;

        var confirmed = await UiFeedback.ConfirmAsync(
            "Удалить задачу?",
            $"Задача «{task.Text}» будет удалена вместе со связями с календарём и фокусом.",
            "Удалить",
            "Отмена",
            isDanger: true);

        if (!confirmed)
            return;

        if (scheduleTaskId == id)
            CloseScheduleComposer();
        if (editingTaskId == id)
            CancelEdit();

        PlannerState.RemoveTaskAndDetachLinks(WorkspaceId, id);
        UiFeedback.ShowInfo($"Задача «{task.Text}» удалена.");
    }

    private void ToggleFocusTask(string taskId)
    {
        taskMenuId = null;
        var task = Tasks.FirstOrDefault(x => x.Id == taskId);
        var newTaskId = Data.ActiveFocusTaskId == taskId ? null : taskId;
        PlannerState.SetActiveFocusTask(WorkspaceId, newTaskId);
        if (task is not null)
            UiFeedback.ShowInfo(newTaskId is null ? "Главный фокус снят." : $"Главный фокус: {task.Text}");
    }

    private void ToggleCalendarLink(string taskId)
    {
        taskMenuId = null;
        var task = Tasks.FirstOrDefault(x => x.Id == taskId);
        if (task is null)
            return;

        if (!string.IsNullOrWhiteSpace(task.LinkedEventId))
        {
            PlannerState.UnscheduleTaskFromCalendar(WorkspaceId, taskId);
            CloseScheduleComposer();
            UiFeedback.ShowInfo("Задача убрана из календаря.");
            return;
        }

        scheduleTaskId = taskId;
        scheduleDateText = (task.DueDate ?? DateTime.Today).ToString("yyyy-MM-dd");
        scheduleAllDay = true;
        scheduleStartTimeText = "09:00";
        scheduleEndTimeText = "10:00";
    }

    private void SaveScheduleToCalendar()
    {
        if (string.IsNullOrWhiteSpace(scheduleTaskId))
            return;

        DateTime? selectedDate = null;
        if (DateTime.TryParse(scheduleDateText, out var parsedDate))
            selectedDate = parsedDate.Date;

        TimeSpan? startTime = null;
        TimeSpan? endTime = null;

        if (!scheduleAllDay)
        {
            if (TimeSpan.TryParse(scheduleStartTimeText, out var parsedStart))
                startTime = parsedStart;
            if (TimeSpan.TryParse(scheduleEndTimeText, out var parsedEnd))
                endTime = parsedEnd;
        }

        PlannerState.ScheduleTaskToCalendar(WorkspaceId, scheduleTaskId, selectedDate, scheduleAllDay, startTime, endTime);
        CloseScheduleComposer();
        UiFeedback.ShowSuccess("Задача добавлена в календарь.");
    }

    private void CloseScheduleComposer()
    {
        scheduleTaskId = null;
        scheduleDateText = DateTime.Today.ToString("yyyy-MM-dd");
        scheduleAllDay = true;
        scheduleStartTimeText = "09:00";
        scheduleEndTimeText = "10:00";
    }

    private void OnScheduleDateChanged(ChangeEventArgs e)
    {
        scheduleDateText = e.Value?.ToString() ?? DateTime.Today.ToString("yyyy-MM-dd");
    }

    private void OnScheduleAllDayChanged(ChangeEventArgs e)
    {
        scheduleAllDay = ReadBool(e.Value);
    }

    private void OnScheduleStartTimeChanged(ChangeEventArgs e)
    {
        scheduleStartTimeText = e.Value?.ToString() ?? "09:00";
    }

    private void OnScheduleEndTimeChanged(ChangeEventArgs e)
    {
        scheduleEndTimeText = e.Value?.ToString() ?? "10:00";
    }

    private void BeginEdit(string taskId)
    {
        var task = Tasks.FirstOrDefault(x => x.Id == taskId);
        if (task is null)
            return;

        editingTaskId = task.Id;
        editText = task.Text;
        editDescription = task.Description;
        editPriority = task.Priority;
        editDueDateText = task.DueDate?.ToString("yyyy-MM-dd") ?? string.Empty;
        editTagsText = string.Join(", ", task.Tags);
        editSubtasksText = string.Join(Environment.NewLine, task.Subtasks.Select(x => x.Text));
    }

    private void CancelEdit()
    {
        editingTaskId = null;
        editText = string.Empty;
        editDescription = string.Empty;
        editPriority = "Средний";
        editDueDateText = string.Empty;
        editTagsText = string.Empty;
        editSubtasksText = string.Empty;
    }

    private void SaveEdit()
    {
        if (string.IsNullOrWhiteSpace(editingTaskId))
            return;

        var task = Tasks.FirstOrDefault(x => x.Id == editingTaskId);
        if (task is null)
            return;

        if (string.IsNullOrWhiteSpace(editText))
            return;

        task.Text = editText.Trim();
        task.Description = editDescription.Trim();
        task.Priority = editPriority;
        task.Tags = ParseTags(editTagsText);
        task.Subtasks = MergeSubtasks(task.Subtasks, editSubtasksText);

        if (DateTime.TryParse(editDueDateText, out var parsedDate))
            task.DueDate = parsedDate.Date;
        else
            task.DueDate = null;

        CancelEdit();
        PlannerState.NotifyChanged();
    }

    private RenderFragment RenderEditCard(string taskId) => builder =>
    {
        var seq = 0;
        builder.OpenElement(seq++, "div");
        builder.AddAttribute(seq++, "class", "enhanced-form-card todo-editor-inline");

        builder.OpenElement(seq++, "input");
        builder.AddAttribute(seq++, "class", "todo-inline-input");
        builder.AddAttribute(seq++, "value", editText);
        builder.AddAttribute(seq++, "placeholder", "Название задачи");
        builder.AddAttribute(seq++, "oninput", EventCallback.Factory.CreateBinder<string>(this, v => editText = v, editText));
        builder.CloseElement();

        builder.OpenElement(seq++, "textarea");
        builder.AddAttribute(seq++, "class", "todo-note-input");
        builder.AddAttribute(seq++, "rows", "2");
        builder.AddAttribute(seq++, "placeholder", "Описание задачи");
        builder.AddAttribute(seq++, "value", editDescription);
        builder.AddAttribute(seq++, "oninput", EventCallback.Factory.CreateBinder<string>(this, v => editDescription = v, editDescription));
        builder.CloseElement();

        builder.OpenElement(seq++, "div");
        builder.AddAttribute(seq++, "class", "todo-meta-row");

        builder.OpenElement(seq++, "label");
        builder.OpenElement(seq++, "span");
        builder.AddContent(seq++, "Срок");
        builder.CloseElement();
        builder.OpenElement(seq++, "input");
        builder.AddAttribute(seq++, "class", "todo-inline-input");
        builder.AddAttribute(seq++, "type", "date");
        builder.AddAttribute(seq++, "value", editDueDateText);
        builder.AddAttribute(seq++, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, OnEditDueDateChanged));
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(seq++, "label");
        builder.OpenElement(seq++, "span");
        builder.AddContent(seq++, "Приоритет");
        builder.CloseElement();
        builder.OpenElement(seq++, "select");
        builder.AddAttribute(seq++, "class", "mode-select");
        builder.AddAttribute(seq++, "value", editPriority);
        builder.AddAttribute(seq++, "onchange", EventCallback.Factory.CreateBinder<string>(this, v => editPriority = v, editPriority));
        foreach (var option in new[] { "Высокий", "Средний", "Низкий" })
        {
            builder.OpenElement(seq++, "option");
            builder.AddContent(seq++, option);
            builder.CloseElement();
        }
        builder.CloseElement();
        builder.CloseElement();

        builder.CloseElement();

        builder.OpenElement(seq++, "div");
        builder.AddAttribute(seq++, "class", "todo-meta-row");

        builder.OpenElement(seq++, "label");
        builder.OpenElement(seq++, "span");
        builder.AddContent(seq++, "Теги");
        builder.CloseElement();
        builder.OpenElement(seq++, "input");
        builder.AddAttribute(seq++, "class", "todo-inline-input");
        builder.AddAttribute(seq++, "value", editTagsText);
        builder.AddAttribute(seq++, "placeholder", "Например: учёба, проект");
        builder.AddAttribute(seq++, "oninput", EventCallback.Factory.CreateBinder<string>(this, v => editTagsText = v, editTagsText));
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(seq++, "label");
        builder.OpenElement(seq++, "span");
        builder.AddContent(seq++, "Подзадачи");
        builder.CloseElement();
        builder.OpenElement(seq++, "textarea");
        builder.AddAttribute(seq++, "class", "todo-note-input compact");
        builder.AddAttribute(seq++, "rows", "3");
        builder.AddAttribute(seq++, "placeholder", "Каждая подзадача с новой строки");
        builder.AddAttribute(seq++, "value", editSubtasksText);
        builder.AddAttribute(seq++, "oninput", EventCallback.Factory.CreateBinder<string>(this, v => editSubtasksText = v, editSubtasksText));
        builder.CloseElement();
        builder.CloseElement();

        builder.CloseElement();

        builder.OpenElement(seq++, "div");
        builder.AddAttribute(seq++, "class", "calendar-form-actions");
        builder.OpenElement(seq++, "button");
        builder.AddAttribute(seq++, "type", "button");
        builder.AddAttribute(seq++, "class", "todo-save-btn");
        builder.AddAttribute(seq++, "onclick", EventCallback.Factory.Create(this, SaveEdit));
        builder.AddContent(seq++, "Сохранить");
        builder.CloseElement();
        builder.OpenElement(seq++, "button");
        builder.AddAttribute(seq++, "type", "button");
        builder.AddAttribute(seq++, "class", "todo-add-btn");
        builder.AddAttribute(seq++, "onclick", EventCallback.Factory.Create(this, CancelEdit));
        builder.AddContent(seq++, "Отмена");
        builder.CloseElement();
        builder.CloseElement();

        builder.CloseElement();
    };

    private void OnEditTextChanged(string value)
    {
        editText = value;
    }

    private void OnEditDescriptionChanged(string value)
    {
        editDescription = value;
    }

    private void OnEditPriorityChanged(string value)
    {
        editPriority = string.IsNullOrWhiteSpace(value) ? "Средний" : value;
    }

    private void OnEditTagsChanged(string value)
    {
        editTagsText = value;
    }

    private void OnEditSubtasksChanged(string value)
    {
        editSubtasksText = value;
    }

    private void OnEditDueDateChanged(ChangeEventArgs e)
    {
        editDueDateText = e.Value?.ToString() ?? string.Empty;
    }

    private static List<string> ParseTags(string text)
        => text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .Distinct(StringComparer.OrdinalIgnoreCase)
               .ToList();

    private static List<TodoSubtaskItem> ParseSubtasks(string text)
        => text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .Select(x => new TodoSubtaskItem { Text = x })
               .ToList();

    private static List<TodoSubtaskItem> MergeSubtasks(List<TodoSubtaskItem> current, string text)
    {
        var lines = text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var result = new List<TodoSubtaskItem>();

        foreach (var line in lines)
        {
            var existing = current.FirstOrDefault(x => string.Equals(x.Text, line, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
                result.Add(existing);
            else
                result.Add(new TodoSubtaskItem { Text = line });
        }

        return result;
    }
}

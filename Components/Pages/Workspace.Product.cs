using Microsoft.AspNetCore.Components;
using Zeno.Models;
using Zeno.Services;

namespace Zeno.Components.Pages;

public partial class Workspace
{
    private bool showQuickCapture;
    private string quickCaptureKind = "task";
    private string quickCaptureText = string.Empty;
    private string quickCaptureDateText = DateTime.Today.ToString("yyyy-MM-dd");

    private static readonly string[] QuickCaptureKinds = ["task", "note", "event"];

    private void ToggleQuickCapture()
    {
        showQuickCapture = !showQuickCapture;
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;

        if (showQuickCapture && string.IsNullOrWhiteSpace(quickCaptureDateText))
            quickCaptureDateText = DateTime.Today.ToString("yyyy-MM-dd");
    }

    private void CloseQuickCapture()
    {
        showQuickCapture = false;
    }

    private void SetQuickCaptureKind(string kind)
    {
        quickCaptureKind = Array.Exists(QuickCaptureKinds, x => string.Equals(x, kind, StringComparison.OrdinalIgnoreCase))
            ? kind
            : "task";
    }

    private void OnQuickCaptureDateChanged(ChangeEventArgs e)
    {
        quickCaptureDateText = e.Value?.ToString() ?? DateTime.Today.ToString("yyyy-MM-dd");
    }

    private async Task SubmitQuickCaptureAsync()
    {
        if (string.IsNullOrWhiteSpace(quickCaptureText))
        {
            UiFeedback.ShowWarning("Сначала добавь короткий текст для быстрого ввода.");
            return;
        }

        var data = PlannerState.GetWorkspaceData(currentWorkspaceId);
        var now = DateTime.Now;
        var today = DateTime.Today;
        var text = quickCaptureText.Trim();

        switch (quickCaptureKind)
        {
            case "event":
                var eventDate = DateTime.TryParse(quickCaptureDateText, out var parsedDate)
                    ? parsedDate.Date
                    : today;

                data.Events.Add(new CalendarEventItem
                {
                    Title = text,
                    Start = eventDate,
                    End = eventDate.AddDays(1),
                    IsAllDay = true,
                    Description = "Добавлено через быстрый ввод."
                });
                UiFeedback.ShowSuccess("Событие добавлено в календарь.");
                break;
            case "note":
                NotesContentHelper.NormalizeWorkspaceNotes(data);
                var noteTab = data.NoteTabs.FirstOrDefault(x => x.Id == data.ActiveNoteTabId) ?? data.NoteTabs.First();
                var currentText = NotesContentHelper.HtmlToPlainText(noteTab.HtmlContent);
                var noteEntry = text;
                var nextText = string.IsNullOrWhiteSpace(currentText)
                    ? noteEntry
                    : $"{currentText}\n\n{noteEntry}";

                noteTab.HtmlContent = NotesContentHelper.PlainTextToHtml(nextText);
                noteTab.UpdatedAt = now;
                data.ActiveNoteTabId = noteTab.Id;
                data.NotesText = nextText;
                UiFeedback.ShowSuccess("Заметка добавлена.");
                break;

            default:
                var dueDate = DateTime.TryParse(quickCaptureDateText, out var parsedTaskDate)
                    ? parsedTaskDate.Date
                    : today;

                data.Todos.Insert(0, new TodoTaskItem
                {
                    Text = text,
                    Priority = "Средний",
                    CreatedAt = now,
                    DueDate = dueDate
                });
                UiFeedback.ShowSuccess("Задача добавлена.");
                break;
        }

        quickCaptureText = string.Empty;
        quickCaptureDateText = today.ToString("yyyy-MM-dd");
        showQuickCapture = false;
        PlannerState.NotifyChanged();
        await InvokeAsync(StateHasChanged);
    }
}

using Microsoft.AspNetCore.Components.Web;
using Zeno.Models;

namespace Zeno.Components.Pages;

public partial class Workspace
{
    private void ToggleSidebar()
    {
        isSidebarCollapsed = !isSidebarCollapsed;
        MarkDirty();
    }

    private void SetViewMode(string mode)
    {
        viewMode = string.Equals(mode, "today", StringComparison.OrdinalIgnoreCase) ? "today" : "canvas";
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
        selectedWidgetId = null;
        MarkDirty();
    }

    private void ToggleTheme()
    {
        isDarkTheme = !isDarkTheme;
        MarkDirty();
    }

    private void ToggleWidgetMenu()
    {
        showWidgetMenu = !showWidgetMenu;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
    }

    private void ToggleWorkspaceMenu()
    {
        workspaceDraftName = CurrentWorkspace.Name;
        workspaceDraftDescription = CurrentWorkspace.Description;
        workspaceDraftAccent = CurrentWorkspace.AccentColor;
        showWorkspaceMenu = !showWorkspaceMenu;
        showWidgetMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
    }

    private void CloseWorkspaceMenu()
    {
        showWorkspaceMenu = false;
        showQuickCapture = false;
    }

    private void ToggleCanvasMoreMenu()
    {
        showCanvasMoreMenu = !showCanvasMoreMenu;
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showQuickCapture = false;
    }

    private void CloseMenus()
    {
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
        selectedWidgetId = null;
    }

    private void SelectWidget(string widgetId)
    {
        selectedWidgetId = widgetId;
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
    }

    private void SaveWorkspaceDetails()
    {
        CurrentWorkspace.Name = string.IsNullOrWhiteSpace(workspaceDraftName) ? CurrentWorkspace.Name : workspaceDraftName.Trim();
        CurrentWorkspace.Description = workspaceDraftDescription.Trim();
        CurrentWorkspace.AccentColor = workspaceDraftAccent;
        showWorkspaceMenu = false;
        UiFeedback.ShowSuccess("Пространство обновлено.");
        MarkDirty();
    }

    private async Task DeleteCurrentWorkspace()
    {
        if (workspaces.Count == 1)
        {
            UiFeedback.ShowWarning("Нельзя удалить последнее пространство.");
            return;
        }

        var workspace = CurrentWorkspace;
        var confirmed = await UiFeedback.ConfirmAsync(
            "Удалить пространство?",
            $"Пространство «{workspace.Name}» будет удалено вместе с его виджетами и данными.",
            "Удалить",
            "Отмена",
            isDanger: true);

        if (!confirmed)
            return;

        var index = workspaces.FindIndex(x => x.Id == workspace.Id);
        if (index < 0)
            return;

        var nextIndex = index > 0 ? index - 1 : 0;
        var nextWorkspaceId = workspaces.Where(x => x.Id != workspace.Id).ElementAt(nextIndex).Id;

        workspaces.RemoveAt(index);
        workspaceWidgets.Remove(workspace.Id);

        currentWorkspaceId = nextWorkspaceId;
        if (!workspaceWidgets.TryGetValue(currentWorkspaceId, out widgets))
        {
            widgets = [];
            workspaceWidgets[currentWorkspaceId] = widgets;
        }

        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;

        PlannerState.RemoveWorkspace(workspace.Id);

        UiFeedback.ShowSuccess($"Пространство «{workspace.Name}» удалено.");
        MarkDirty();
    }

    private void SwitchWorkspace(string workspaceId)
    {
        if (workspaces.Count == 0)
            return;

        if (!workspaces.Any(x => x.Id == workspaceId))
            workspaceId = workspaces[0].Id;

        if (!workspaceWidgets.ContainsKey(workspaceId))
            workspaceWidgets[workspaceId] = [];

        currentWorkspaceId = workspaceId;
        widgets = workspaceWidgets[workspaceId];
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
        selectedWidgetId = null;
        MarkDirty();
    }

    private async Task RemoveWidget(string id)
    {
        var target = widgets.FirstOrDefault(x => x.Id == id);
        if (target is null)
            return;

        widgets.Remove(target);
        if (selectedWidgetId == id)
            selectedWidgetId = null;

        var hasSameType = widgets.Any(x => x.Type == target.Type);
        if (!hasSameType)
            PlannerState.ClearDataForWidgetType(currentWorkspaceId, target.Type);

        UiFeedback.ShowInfo($"Виджет «{(string.IsNullOrWhiteSpace(target.Title) ? GetDefaultWidgetTitle(target.Type) : target.Title)}» удалён.");
        MarkDirty();
        await InvokeAsync(StateHasChanged);
    }

    private void StartLibraryDrag(string type)
    {
        draggedLibraryWidgetType = type;
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showCanvasMoreMenu = false;
        showQuickCapture = false;
        selectedWidgetId = null;
    }

    private void EndLibraryDrag()
    {
        draggedLibraryWidgetType = null;
    }

    private void HandleCanvasDrop(DragEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(draggedLibraryWidgetType))
            return;

        var x = Math.Max(16, (int)e.OffsetX - 40);
        var y = Math.Max(16, (int)e.OffsetY - 28);

        if (snapToGrid)
        {
            x = Snap(x);
            y = Snap(y);
        }

        var widget = CreateWidget(draggedLibraryWidgetType, x, y);
        widgets.Add(widget);
        BringToFront(widget);
        selectedWidgetId = widget.Id;
        UiFeedback.ShowSuccess($"Добавлен виджет «{GetDefaultWidgetTitle(draggedLibraryWidgetType)}».");
        draggedLibraryWidgetType = null;
        MarkDirty();
    }
}

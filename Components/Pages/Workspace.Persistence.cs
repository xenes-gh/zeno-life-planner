using Microsoft.JSInterop;
using Zeno.Models;

namespace Zeno.Components.Pages;

public partial class Workspace
{
    private WorkspaceInfo ResolveCurrentWorkspace()
    {
        if (workspaces.Count == 0)
            throw new InvalidOperationException("Workspace collection is empty.");

        var current = workspaces.FirstOrDefault(x => x.Id == currentWorkspaceId);
        if (current is not null)
            return current;

        currentWorkspaceId = workspaces[0].Id;
        if (!workspaceWidgets.TryGetValue(currentWorkspaceId, out widgets))
        {
            widgets = [];
            workspaceWidgets[currentWorkspaceId] = widgets;
        }

        return workspaces[0];
    }

    private void MarkDirty()
    {
        if (isHydrating)
            return;

        ScheduleAutosave();
        _ = InvokeAsync(StateHasChanged);
    }

    private void ScheduleAutosave(TimeSpan? delay = null)
    {
        if (isHydrating)
            return;

        autoSaveCts?.Cancel();
        autoSaveCts?.Dispose();
        autoSaveCts = new CancellationTokenSource();
        var token = autoSaveCts.Token;
        var effectiveDelay = delay ?? TimeSpan.FromMilliseconds(650);
        _ = PersistAfterDelayAsync(effectiveDelay, token);
    }

    private async Task PersistAfterDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
                return;

            await SaveSnapshotAsync();
        }
        catch (TaskCanceledException)
        {
        }
    }

    private WorkspacePersistenceSnapshot BuildSnapshot()
    {
        return new WorkspacePersistenceSnapshot
        {
            Workspaces = workspaces.Select(x => new WorkspaceInfo
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Emoji = x.Emoji,
                AccentColor = x.AccentColor
            }).ToList(),
            WorkspaceWidgets = workspaceWidgets.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Select(CloneWidget).ToList()),
            UserTemplates = userTemplates.Select(ToSnapshot).ToList(),
            WorkspaceData = PlannerState.ExportSnapshot(),
            CurrentWorkspaceId = currentWorkspaceId,
            ViewMode = viewMode,
            SnapToGrid = snapToGrid,
            HideWidgetHeaders = hideWidgetHeaders,
            IsSidebarCollapsed = isSidebarCollapsed,
            IsDarkTheme = isDarkTheme,
            ZIndexSeed = zIndexSeed
        };
    }

    private async Task SaveSnapshotAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(currentUserId))
                throw new InvalidOperationException("User identifier is not available.");

            await Database.SaveWorkspaceSnapshotAsync(currentUserId, BuildSnapshot());
            hasSaveError = false;
        }
        catch
        {
            hasSaveError = true;
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadSnapshotAsync()
    {
        try
        {
            isHydrating = true;

            if (string.IsNullOrWhiteSpace(currentUserId))
                return;

            var snapshot = await Database.LoadWorkspaceSnapshotAsync(currentUserId);
            if (snapshot is null || snapshot.Workspaces.Count == 0 || snapshot.WorkspaceWidgets.Count == 0)
            {
                hasSaveError = false;
                return;
            }

            ApplySnapshot(snapshot);
            hasSaveError = false;
        }
        catch
        {
            hasSaveError = true;
            UiFeedback.ShowWarning("Не удалось восстановить сохранённое состояние из базы данных. Загружена стандартная версия.");
        }
        finally
        {
            isHydrating = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void ApplySnapshot(WorkspacePersistenceSnapshot snapshot)
    {
        workspaces.Clear();
        workspaceWidgets.Clear();
        userTemplates.Clear();

        workspaces.AddRange(snapshot.Workspaces.Select(x => new WorkspaceInfo
        {
            Id = x.Id,
            Name = x.Name,
            Description = x.Description,
            Emoji = x.Emoji,
            AccentColor = string.IsNullOrWhiteSpace(x.AccentColor) ? "#3D8CFF" : x.AccentColor
        }));

        foreach (var (workspaceId, savedWidgets) in snapshot.WorkspaceWidgets)
            workspaceWidgets[workspaceId] = savedWidgets.Select(CloneWidget).ToList();

        foreach (var template in snapshot.UserTemplates)
            userTemplates.Add(FromSnapshot(template));

        PlannerState.ImportSnapshot(snapshot.WorkspaceData);

        currentWorkspaceId = workspaces.Any(x => x.Id == snapshot.CurrentWorkspaceId)
            ? snapshot.CurrentWorkspaceId
            : workspaces.First().Id;
        widgets = workspaceWidgets.TryGetValue(currentWorkspaceId, out var currentWidgets)
            ? currentWidgets
            : [];
        viewMode = string.Equals(snapshot.ViewMode, "today", StringComparison.OrdinalIgnoreCase) ? "today" : "canvas";
        snapToGrid = snapshot.SnapToGrid;
        hideWidgetHeaders = snapshot.HideWidgetHeaders;
        isSidebarCollapsed = snapshot.IsSidebarCollapsed;
        isDarkTheme = snapshot.IsDarkTheme;
        zIndexSeed = Math.Max(snapshot.ZIndexSeed, workspaceWidgets.Values.SelectMany(x => x).DefaultIfEmpty().Max(x => x?.ZIndex ?? 1));
    }

    private static WidgetInstance CloneWidget(WidgetInstance source)
        => new()
        {
            Id = source.Id,
            Type = source.Type,
            Title = source.Title,
            DisplayMode = source.DisplayMode,
            TodoView = source.TodoView,
            X = source.X,
            Y = source.Y,
            Width = source.Width,
            Height = source.Height,
            ZIndex = source.ZIndex,
            IsFloating = source.IsFloating,
            FloatingX = source.FloatingX,
            FloatingY = source.FloatingY,
            FloatingWidth = source.FloatingWidth,
            FloatingHeight = source.FloatingHeight,
            IsLocked = source.IsLocked,
            ShowTaskTags = source.ShowTaskTags,
            ShowTaskFilters = source.ShowTaskFilters,
            WeatherCity = source.WeatherCity
        };

    private static WorkspaceTemplateSnapshot ToSnapshot(WorkspaceTemplateVm template)
        => new()
        {
            Id = template.Id,
            Name = template.Name,
            Description = template.Description,
            AccentColor = template.AccentColor,
            Category = template.Category.ToString(),
            Widgets = template.Widgets.Select(x => new WidgetBlueprintSnapshot
            {
                Type = x.Type,
                X = x.X,
                Y = x.Y,
                Width = x.Width,
                Height = x.Height,
                IsLocked = x.IsLocked,
                TodoView = x.TodoView
            }).ToList()
        };

    private WorkspaceTemplateVm FromSnapshot(WorkspaceTemplateSnapshot template)
        => new(
            template.Id,
            template.Name,
            template.Description,
            string.IsNullOrWhiteSpace(template.AccentColor) ? "#3D8CFF" : template.AccentColor,
            Enum.TryParse<TemplateCategory>(template.Category, out var category) ? category : TemplateCategory.User,
            template.Widgets.Select(x => new WidgetBlueprint(x.Type, x.X, x.Y, x.Width, x.Height, x.IsLocked, x.TodoView)).ToList());
}

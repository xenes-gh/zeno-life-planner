using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Zeno.Models;

namespace Zeno.Components.Pages;

public partial class Workspace
{
    private void AddWidget(string type)
    {
        showWidgetMenu = false;
        var widget = CreateWidget(type, 48 + widgets.Count * 22, 48 + widgets.Count * 18);
        widgets.Add(widget);
        BringToFront(widget);
        selectedWidgetId = widget.Id;
        UiFeedback.ShowSuccess($"Добавлен виджет «{GetDefaultWidgetTitle(type)}».");
        MarkDirty();
    }

    private void AddWidgetFromMenu(string type)
    {
        AddWidget(type);
    }

    private WidgetInstance CreateWidget(string type, int x, int y)
    {
        var definition = WidgetCatalog.Find(type);
        return new WidgetInstance
        {
            Id = Guid.NewGuid().ToString(),
            Type = type,
            Title = definition.Title,
            DisplayMode = "normal",
            TodoView = "list",
            ShowTaskFilters = false,
            X = x,
            Y = y,
            Width = definition.Width,
            Height = definition.Height,
            FloatingX = 96 + widgets.Count(x => x.IsFloating) * 26,
            FloatingY = 96 + widgets.Count(x => x.IsFloating) * 22,
            FloatingWidth = Math.Max(320, Math.Min(420, definition.Width)),
            FloatingHeight = Math.Max(220, Math.Min(520, definition.Height)),
            ZIndex = ++zIndexSeed
        };
    }

    private void StartDrag(WidgetInstance widget, MouseEventArgs _)
    {
        if (widget.IsLocked)
            return;

        BringToFront(widget);
    }

    private void StartResize(WidgetInstance widget, MouseEventArgs _)
    {
        if (widget.IsLocked)
            return;

        BringToFront(widget);
    }

    private void ToggleSnapToGrid()
    {
        snapToGrid = !snapToGrid;
        UiFeedback.ShowInfo(snapToGrid ? "Привязка к сетке включена." : "Привязка к сетке выключена.");
        MarkDirty();
    }

    private void ToggleWidgetHeadersVisibility()
    {
        hideWidgetHeaders = !hideWidgetHeaders;
        UiFeedback.ShowInfo(hideWidgetHeaders ? "Шапки виджетов скрываются до выбора." : "Шапки виджетов всегда видны.");
        MarkDirty();
    }

    private Task ToggleWidgetLockAsync(WidgetInstance widget)
    {
        widget.IsLocked = !widget.IsLocked;
        if (!widget.IsLocked)
            BringToFront(widget);

        UiFeedback.ShowInfo(widget.IsLocked ? "Виджет зафиксирован." : "Фиксация виджета снята.");
        MarkDirty();
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task DuplicateWidgetAsync(WidgetInstance widget)
    {
        var clone = new WidgetInstance
        {
            Id = Guid.NewGuid().ToString(),
            Type = widget.Type,
            Title = string.IsNullOrWhiteSpace(widget.Title) ? GetDefaultWidgetTitle(widget.Type) : $"{widget.Title} (копия)",
            DisplayMode = widget.DisplayMode,
            TodoView = widget.TodoView,
            ShowTaskTags = widget.ShowTaskTags,
            ShowTaskFilters = widget.ShowTaskFilters,
            WeatherCity = widget.WeatherCity,
            X = snapToGrid ? Snap(widget.X + GridSize) : widget.X + 24,
            Y = snapToGrid ? Snap(widget.Y + GridSize) : widget.Y + 24,
            Width = widget.Width,
            Height = widget.Height,
            IsFloating = false,
            FloatingX = widget.FloatingX + 28,
            FloatingY = widget.FloatingY + 28,
            FloatingWidth = widget.FloatingWidth,
            FloatingHeight = widget.FloatingHeight,
            ZIndex = ++zIndexSeed,
            IsLocked = false
        };

        widgets.Add(clone);
        BringToFront(clone);
        selectedWidgetId = clone.Id;
        UiFeedback.ShowSuccess("Виджет продублирован.");
        MarkDirty();
        StateHasChanged();
        return Task.CompletedTask;
    }

    private void AutoArrangeWidgets()
    {
        var x = CanvasPadding;
        var y = CanvasPadding;
        var rowHeight = 0;
        const int maxCanvasWidth = 1220;
        const int gap = 24;

        foreach (var widget in widgets.OrderBy(w => w.ZIndex))
        {
            if (widget.IsLocked || widget.IsFloating)
                continue;

            if (x + widget.Width > maxCanvasWidth)
            {
                x = CanvasPadding;
                y += rowHeight + gap;
                rowHeight = 0;
            }

            widget.X = snapToGrid ? Snap(x) : x;
            widget.Y = snapToGrid ? Snap(y) : y;
            rowHeight = Math.Max(rowHeight, widget.Height);
            x += widget.Width + gap;
        }

        UiFeedback.ShowInfo("Виджеты разложены по холсту.");
        MarkDirty();
    }

    private void FloatFirstOrCreateWidget(string type)
    {
        if (type is not ("timer" or "todo"))
            return;

        var widget = widgets.FirstOrDefault(x => x.Type == type);
        if (widget is null)
        {
            widget = CreateWidget(type, 48 + widgets.Count * 22, 48 + widgets.Count * 18);
            widgets.Add(widget);
        }

        if (!widget.IsFloating)
            PrepareWidgetForFloating(widget);

        widget.IsFloating = true;
        BringToFront(widget);
        selectedWidgetId = widget.Id;
        showCanvasMoreMenu = false;
        UiFeedback.ShowSuccess($"Виджет «{(string.IsNullOrWhiteSpace(widget.Title) ? GetDefaultWidgetTitle(widget.Type) : widget.Title)}» вынесен поверх.");
        MarkDirty();
    }

    private Task ToggleWidgetFloatingAsync(WidgetInstance widget)
    {
        if (widget.Type is not ("timer" or "todo"))
            return Task.CompletedTask;

        if (!widget.IsFloating)
        {
            PrepareWidgetForFloating(widget);
            widget.IsFloating = true;
            selectedWidgetId = widget.Id;
            BringToFront(widget);
            UiFeedback.ShowSuccess($"Виджет «{(string.IsNullOrWhiteSpace(widget.Title) ? GetDefaultWidgetTitle(widget.Type) : widget.Title)}» вынесен поверх.");
        }
        else
        {
            widget.IsFloating = false;
            selectedWidgetId = widget.Id;
            BringToFront(widget);
            UiFeedback.ShowInfo("Виджет возвращён на холст.");
        }

        MarkDirty();
        StateHasChanged();
        return Task.CompletedTask;
    }

    private void PrepareWidgetForFloating(WidgetInstance widget)
    {
        widget.FloatingWidth = Math.Max(300, widget.FloatingWidth > 0 ? widget.FloatingWidth : Math.Min(widget.Width, 420));
        widget.FloatingHeight = Math.Max(210, widget.FloatingHeight > 0 ? widget.FloatingHeight : Math.Min(widget.Height, 520));

        if (widget.FloatingX <= 0 || widget.FloatingY <= 0)
        {
            var offset = widgets.Count(x => x.IsFloating) * 28;
            widget.FloatingX = 96 + offset;
            widget.FloatingY = 96 + offset;
        }
    }

    [JSInvokable]
    public Task BringToFrontFromJs(string widgetId)
    {
        var widget = widgets.FirstOrDefault(x => x.Id == widgetId);
        if (widget is not null)
        {
            BringToFront(widget);
            selectedWidgetId = widget.Id;
            StateHasChanged();
        }

        return Task.CompletedTask;
    }

    [JSInvokable]
    public Task UpdateWidgetRect(string widgetId, int x, int y, int width, int height)
    {
        var widget = widgets.FirstOrDefault(xw => xw.Id == widgetId);
        if (widget is null)
            return Task.CompletedTask;

        widget.X = Math.Max(16, x);
        widget.Y = Math.Max(16, y);
        widget.Width = Math.Max(260, width);
        widget.Height = Math.Max(180, height);
        MarkDirty();
        StateHasChanged();
        return Task.CompletedTask;
    }

    [JSInvokable]
    public Task UpdateFloatingWidgetRect(string widgetId, int x, int y, int width, int height)
    {
        var widget = widgets.FirstOrDefault(xw => xw.Id == widgetId);
        if (widget is null)
            return Task.CompletedTask;

        widget.FloatingX = Math.Max(8, x);
        widget.FloatingY = Math.Max(8, y);
        widget.FloatingWidth = Math.Max(280, width);
        widget.FloatingHeight = Math.Max(190, height);
        MarkDirty();
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task BringToFrontAsync(WidgetInstance widget)
    {
        selectedWidgetId = widget.Id;
        if (!widget.IsLocked)
            BringToFront(widget);

        return Task.CompletedTask;
    }

    private void BringToFront(WidgetInstance widget)
    {
        widget.ZIndex = ++zIndexSeed;
    }

    private int Snap(int value)
    {
        return Math.Max(16, (int)Math.Round(value / (double)GridSize) * GridSize);
    }
}

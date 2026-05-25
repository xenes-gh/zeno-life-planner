namespace Zeno.Models;

public class WidgetInstance
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Type { get; set; } = "todo";
    public string Title { get; set; } = string.Empty;
    public string DisplayMode { get; set; } = "normal";
    public string TodoView { get; set; } = "list";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 320;
    public int Height { get; set; } = 240;
    public int ZIndex { get; set; } = 1;
    public bool IsFloating { get; set; }
    public int FloatingX { get; set; } = 80;
    public int FloatingY { get; set; } = 80;
    public int FloatingWidth { get; set; } = 340;
    public int FloatingHeight { get; set; } = 260;
    public bool IsLocked { get; set; }
    public bool ShowTaskTags { get; set; }
    public bool ShowTaskFilters { get; set; }
    public string WeatherCity { get; set; } = "Riga";
}

namespace Zeno.Models;

public class WorkspaceInfo
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "Работа";
    public string Description { get; set; } = string.Empty;
    public string Emoji { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "#3D8CFF";
}

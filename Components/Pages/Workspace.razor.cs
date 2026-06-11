using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using Zeno.Models;
using Zeno.Services;
using Zeno.Components;

namespace Zeno.Components.Pages;

public partial class Workspace : ComponentBase, IAsyncDisposable
{
    [Inject] private PlannerStateService PlannerState { get; set; } = default!;
    [Inject] private UiFeedbackService UiFeedback { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] private AppDatabaseService Database { get; set; } = default!;

    private const int GridSize = 20;
    private const int CanvasPadding = 24;
    private const string StorageKey = "zeno.workspace.snapshot.v24";

    private readonly List<WorkspaceInfo> workspaces = [];
    private readonly List<WidgetCatalogItem> widgetTypes = WidgetCatalog.All.ToList();
    private readonly List<WorkspaceTemplateVm> builtInTemplates = [];
    private readonly List<WorkspaceTemplateVm> userTemplates = [];
    private readonly Dictionary<string, List<WidgetInstance>> workspaceWidgets = new();
    private readonly string[] accentPalette = ["#3D8CFF", "#7C5CFF", "#23B26D", "#F59E0B", "#EC4899", "#0EA5E9"];

    private string currentWorkspaceId = "work";
    private List<WidgetInstance> widgets = [];
    private string? draggedLibraryWidgetType;
    private string? selectedWidgetId;
    private ElementReference canvasRef;
    private ElementReference floatingLayerRef;
    private DotNetObjectReference<Workspace>? dotNetRef;
    private int zIndexSeed = 10;
    private bool showWidgetMenu;
    private bool showWorkspaceMenu;
    private bool showCanvasMoreMenu;
    private bool isSidebarCollapsed;
    private bool snapToGrid = true;
    private bool hideWidgetHeaders = true;
    private bool isDarkTheme;
    private string viewMode = "canvas";
    private bool showCreateWorkspaceModal;
    private bool showSaveTemplateModal;
    private string workspaceDraftName = string.Empty;
    private string workspaceDraftDescription = string.Empty;
    private string workspaceDraftAccent = "#3D8CFF";
    private string createWorkspaceName = string.Empty;
    private string saveTemplateName = string.Empty;
    private string saveTemplateDescription = string.Empty;
    private string selectedTemplateId = "tpl-empty";
    private CancellationTokenSource? autoSaveCts;
    private bool hasSaveError;
    private bool isHydrating;
    private string currentUserId = string.Empty;

    private WorkspaceInfo CurrentWorkspace => ResolveCurrentWorkspace();
    private string WorkspaceStyle => $"--workspace-accent: {CurrentWorkspace.AccentColor};";
    private bool ShouldShowSaveOverlay => hasSaveError;
    private IEnumerable<WidgetInstance> FloatingWidgets => widgets.Where(x => x.IsFloating);
    private const string SaveOverlayText = "Не удалось сохранить изменения";
    private IEnumerable<WorkspaceTemplateVm> EmptyTemplates => builtInTemplates.Where(x => x.Category == TemplateCategory.Empty);
    private IEnumerable<WorkspaceTemplateVm> ReadyTemplates => builtInTemplates.Where(x => x.Category == TemplateCategory.Ready);

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        currentUserId = authState.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        InitializeTemplates();
        InitializeDefaultWorkspaces();
        widgets = workspaceWidgets[currentWorkspaceId];
        PlannerState.Changed += HandlePlannerStateChanged;
        PlannerState.TimerSessionCompleted += HandleTimerSessionCompleted;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        dotNetRef ??= DotNetObjectReference.Create(this);

        if (viewMode == "canvas")
        {
            await JS.InvokeVoidAsync("workspaceDrag.init", canvasRef, dotNetRef);
            await JS.InvokeVoidAsync("workspaceDrag.setOptions", new { snap = snapToGrid, gridSize = GridSize });
        }

        if (widgets.Any(x => x.IsFloating))
            await JS.InvokeVoidAsync("workspaceDrag.init", floatingLayerRef, dotNetRef);

        if (firstRender)
            await LoadSnapshotAsync();
    }

    public async ValueTask DisposeAsync()
    {
        PlannerState.Changed -= HandlePlannerStateChanged;
        PlannerState.TimerSessionCompleted -= HandleTimerSessionCompleted;
        autoSaveCts?.Cancel();
        autoSaveCts?.Dispose();
        dotNetRef?.Dispose();
        await Task.CompletedTask;
    }

    private void HandlePlannerStateChanged()
    {
        if (!isHydrating)
            ScheduleAutosave(TimeSpan.FromMilliseconds(900));

        _ = InvokeAsync(StateHasChanged);
    }

    private void HandleTimerSessionCompleted(FocusTimerCompletionNotice notice)
    {
        var title = notice.Mode == "Перерыв" ? "Перерыв завершён" : "Фокус завершён";
        var nextLabel = notice.NextSessionKind == "break"
            ? "Можно сделать перерыв."
            : "Можно вернуться к фокусу.";

        UiFeedback.ShowSuccess($"{title}. {nextLabel}", 4200);
        _ = NotifyTimerCompletionAsync(title, nextLabel);
    }

    private async Task NotifyTimerCompletionAsync(string title, string body)
    {
        try
        {
            await InvokeAsync(() => JS.InvokeVoidAsync("workspaceNotifications.notifyTimerComplete", new { title, body }).AsTask());
        }
        catch
        {
        }
    }

    private Task HandleWidgetDefinitionChangedAsync()
    {
        MarkDirty();
        return Task.CompletedTask;
    }

    private static string GetDefaultWidgetTitle(string type) => WidgetCatalog.GetTitle(type);
}

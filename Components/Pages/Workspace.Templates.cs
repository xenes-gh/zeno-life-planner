using Zeno.Models;

namespace Zeno.Components.Pages;

public partial class Workspace
{
    private void InitializeTemplates()
    {
        builtInTemplates.Clear();
        builtInTemplates.AddRange(
        [
            new WorkspaceTemplateVm(
                "tpl-empty",
                "Пустое пространство",
                "Полностью чистый холст без виджетов. Подходит, если хочешь собрать систему с нуля.",
                "#3D8CFF",
                TemplateCategory.Empty,
                []),
            new WorkspaceTemplateVm(
                "tpl-grid",
                "Пустая сетка",
                "Тоже пустой холст, но идеально подходит для аккуратной ручной раскладки по сетке.",
                "#7C5CFF",
                TemplateCategory.Empty,
                []),
            new WorkspaceTemplateVm(
                "tpl-work",
                "Рабочий ритм",
                "Календарь, задачи, фокус и статистика для рабочих будней.",
                "#3D8CFF",
                TemplateCategory.Ready,
                [
                    new WidgetBlueprint("timer", 28, 28, 310, 230),
                    new WidgetBlueprint("calendar", 360, 28, 400, 260),
                    new WidgetBlueprint("todo", 280, 330, 310, 230),
                    new WidgetBlueprint("stats", 710, 330, 320, 320),
                    new WidgetBlueprint("habit", 280, 570, 360, 230)
                ]),
            new WorkspaceTemplateVm(
                "tpl-study",
                "Учебный спринт",
                "Для дедлайнов, подготовки и спокойной учёбы с фокусом на задачах и заметках.",
                "#7C5CFF",
                TemplateCategory.Ready,
                [
                    new WidgetBlueprint("calendar", 28, 28, 400, 260),
                    new WidgetBlueprint("todo", 460, 28, 320, 240),
                    new WidgetBlueprint("notes", 810, 28, 340, 230),
                    new WidgetBlueprint("timer", 460, 300, 310, 230),
                    new WidgetBlueprint("stats", 810, 290, 320, 320)
                ]),
            new WorkspaceTemplateVm(
                "tpl-personal",
                "Личный ритм",
                "Для привычек, событий и мягкого планирования без перегруза.",
                "#23B26D",
                TemplateCategory.Ready,
                [
                    new WidgetBlueprint("habit", 28, 28, 360, 230),
                    new WidgetBlueprint("calendar", 420, 28, 400, 260),
                    new WidgetBlueprint("notes", 850, 28, 340, 230),
                    new WidgetBlueprint("stats", 420, 320, 320, 320),
                    new WidgetBlueprint("todo", 770, 320, 320, 240)
                ]),
            new WorkspaceTemplateVm(
                "tpl-minimal",
                "Минимальный старт",
                "Один список дел и заметки. Хороший вариант, когда нужен очень лёгкий вход.",
                "#0EA5E9",
                TemplateCategory.Ready,
                [
                    new WidgetBlueprint("todo", 60, 60, 320, 240),
                    new WidgetBlueprint("notes", 420, 60, 360, 240)
                ])
        ]);
    }

    private void InitializeDefaultWorkspaces()
    {
        workspaces.Clear();
        workspaceWidgets.Clear();

        CreateDefaultWorkspace("work", "Работа", "Основной рабочий холст", "tpl-work");
        CreateDefaultWorkspace("study", "Учёба", "Материалы и задачи для обучения", "tpl-study");
        CreateDefaultWorkspace("personal", "Личное", "Личные планы и заметки", "tpl-personal");
    }

    private void CreateDefaultWorkspace(string id, string name, string description, string templateId)
    {
        var template = GetTemplateById(templateId) ?? throw new InvalidOperationException("Template not found");
        workspaces.Add(new WorkspaceInfo
        {
            Id = id,
            Name = name,
            Description = description,
            Emoji = string.Empty,
            AccentColor = template.AccentColor
        });
        workspaceWidgets[id] = InstantiateTemplateWidgets(template);
    }

    private void CreateWorkspace()
    {
        showWidgetMenu = false;
        showWorkspaceMenu = false;
        showSaveTemplateModal = false;
        showCreateWorkspaceModal = true;
        selectedTemplateId = "tpl-empty";
        createWorkspaceName = GetNextWorkspaceName();
    }

    private void CloseCreateWorkspaceModal()
    {
        showCreateWorkspaceModal = false;
    }

    private void SelectTemplate(string templateId)
    {
        selectedTemplateId = templateId;
    }

    private void CreateWorkspaceFromTemplate()
    {
        var template = GetTemplateById(selectedTemplateId) ?? builtInTemplates.First();
        var name = string.IsNullOrWhiteSpace(createWorkspaceName) ? GetNextWorkspaceName() : createWorkspaceName.Trim();

        var newWorkspace = new WorkspaceInfo
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            Description = template.Category == TemplateCategory.Empty ? string.Empty : template.Description,
            Emoji = string.Empty,
            AccentColor = template.AccentColor
        };

        workspaces.Add(newWorkspace);
        workspaceWidgets[newWorkspace.Id] = InstantiateTemplateWidgets(template);
        PlannerState.GetWorkspaceData(newWorkspace.Id);

        currentWorkspaceId = newWorkspace.Id;
        widgets = workspaceWidgets[currentWorkspaceId];
        showCreateWorkspaceModal = false;
        createWorkspaceName = string.Empty;
        UiFeedback.ShowSuccess($"Пространство «{newWorkspace.Name}» создано.");
        MarkDirty();
    }

    private void OpenSaveTemplateModal()
    {
        saveTemplateName = BuildUniqueTemplateName(CurrentWorkspace.Name);
        saveTemplateDescription = string.IsNullOrWhiteSpace(CurrentWorkspace.Description)
            ? "Пользовательский шаблон на основе текущего рабочего пространства."
            : CurrentWorkspace.Description;
        showSaveTemplateModal = true;
        showWidgetMenu = false;
        showWorkspaceMenu = false;
    }

    private void CloseSaveTemplateModal()
    {
        showSaveTemplateModal = false;
    }

    private void SaveCurrentWorkspaceAsTemplate()
    {
        var name = string.IsNullOrWhiteSpace(saveTemplateName) ? BuildUniqueTemplateName(CurrentWorkspace.Name) : saveTemplateName.Trim();
        var description = string.IsNullOrWhiteSpace(saveTemplateDescription)
            ? "Пользовательский шаблон для нового пространства."
            : saveTemplateDescription.Trim();

        userTemplates.Add(new WorkspaceTemplateVm(
            Guid.NewGuid().ToString(),
            name,
            description,
            CurrentWorkspace.AccentColor,
            TemplateCategory.User,
            widgets.Select(CloneBlueprint).ToList()));

        showSaveTemplateModal = false;
        UiFeedback.ShowSuccess($"Шаблон «{name}» сохранён.");
        MarkDirty();
    }

    private async Task DeleteUserTemplateAsync(string templateId)
    {
        var template = userTemplates.FirstOrDefault(x => x.Id == templateId);
        if (template is null)
            return;

        var confirmed = await UiFeedback.ConfirmAsync(
            "Удалить шаблон?",
            $"Шаблон «{template.Name}» будет удалён из списка «Мои шаблоны».",
            "Удалить",
            "Отмена",
            isDanger: true);

        if (!confirmed)
            return;

        userTemplates.Remove(template);
        if (selectedTemplateId == templateId)
            selectedTemplateId = builtInTemplates.FirstOrDefault()?.Id ?? "tpl-empty";

        UiFeedback.ShowInfo($"Шаблон «{template.Name}» удалён.");
        MarkDirty();
        await InvokeAsync(StateHasChanged);
    }


    private static WidgetBlueprint CloneBlueprint(WidgetInstance widget)
    {
        return new WidgetBlueprint(widget.Type, widget.X, widget.Y, widget.Width, widget.Height, widget.IsLocked, widget.TodoView);
    }

    private string GetNextWorkspaceName()
    {
        return $"Пространство {workspaces.Count + 1}";
    }

    private string BuildUniqueTemplateName(string baseName)
    {
        var existingNames = userTemplates.Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seed = string.IsNullOrWhiteSpace(baseName) ? "Мой шаблон" : $"{baseName} — шаблон";
        if (!existingNames.Contains(seed))
            return seed;

        var counter = 2;
        while (existingNames.Contains($"{seed} {counter}"))
        {
            counter++;
        }

        return $"{seed} {counter}";
    }

    private string TemplateWidgetLabel(WorkspaceTemplateVm template)
    {
        return TemplateWidgetLabel(template.Widgets.Count);
    }

    private static string TemplateWidgetLabel(int count)
    {
        return count switch
        {
            0 => "Без виджетов",
            1 => "1 виджет",
            < 5 => $"{count} виджета",
            _ => $"{count} виджетов"
        };
    }

    private WorkspaceTemplateVm? GetTemplateById(string? templateId)
    {
        if (string.IsNullOrWhiteSpace(templateId))
            return null;

        return builtInTemplates.Concat(userTemplates).FirstOrDefault(x => x.Id == templateId);
    }

    private List<WidgetInstance> InstantiateTemplateWidgets(WorkspaceTemplateVm template)
    {
        var result = new List<WidgetInstance>();
        foreach (var blueprint in template.Widgets)
        {
            result.Add(new WidgetInstance
            {
                Id = Guid.NewGuid().ToString(),
                Type = blueprint.Type,
                Title = GetDefaultWidgetTitle(blueprint.Type),
                DisplayMode = "normal",
                TodoView = blueprint.TodoView,
                X = blueprint.X,
                Y = blueprint.Y,
                Width = blueprint.Width,
                Height = blueprint.Height,
                FloatingX = 96 + result.Count * 26,
                FloatingY = 96 + result.Count * 22,
                FloatingWidth = Math.Max(320, Math.Min(420, blueprint.Width)),
                FloatingHeight = Math.Max(220, Math.Min(520, blueprint.Height)),
                IsLocked = blueprint.IsLocked,
                ZIndex = ++zIndexSeed
            });
        }

        return result;
    }

    private sealed record WidgetMenuItem(string Type, string Title, string Description);
    private sealed record WidgetBlueprint(string Type, int X, int Y, int Width, int Height, bool IsLocked = false, string TodoView = "list");
    private sealed record WorkspaceTemplateVm(string Id, string Name, string Description, string AccentColor, TemplateCategory Category, List<WidgetBlueprint> Widgets);

    private enum TemplateCategory
    {
        Empty,
        Ready,
        User
    }
}

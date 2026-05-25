namespace Zeno.Components;

public sealed record WidgetCatalogItem(string Type, string Title, string Description, int Width, int Height);

public static class WidgetCatalog
{
    public static readonly IReadOnlyList<WidgetCatalogItem> All =
    [
        new("overview", "Сводка дня", "Краткий обзор задач, событий и фокуса", 520, 190),
        new("calendar", "Календарь", "План встреч и дедлайнов", 400, 260),
        new("upcoming-events", "Ближайшие события", "События сегодня или ближайшая встреча", 320, 220),
        new("date", "Сегодняшняя дата", "День недели, число и месяц", 280, 180),
        new("weather", "Погода", "Прогноз на сегодня и ближайшие дни", 340, 230),
        new("todo", "Список дел", "Чек-лист текущих задач", 320, 240),
        new("habit", "Трекер привычек", "Ежедневные отметки по привычкам", 360, 240),
        new("timer", "Фокус-таймер", "Таймер для рабочих сессий", 310, 230),
        new("notes", "Заметки", "Идеи и быстрые записи", 340, 230),
        new("stats", "Статистика", "Графики активности и прогресса", 340, 320),
        new("budget", "Бюджет", "Доходы, траты и динамика месяца", 360, 260),
        new("projects", "Проекты", "Прогресс, дедлайны и загрузка", 360, 260),
        new("nutrition", "Питание", "Калории, вода и режим питания", 360, 260),
        new("activity", "Активность", "Тренировки, шаги и нагрузка", 360, 260),
        new("mood", "Настроение", "Самочувствие, энергия и восстановление", 340, 240)
    ];

    public static WidgetCatalogItem Find(string type)
        => All.FirstOrDefault(x => x.Type == type) ?? new WidgetCatalogItem(type, "Виджет", "Пользовательский виджет", 320, 240);

    public static string GetTitle(string type) => Find(type).Title;
}

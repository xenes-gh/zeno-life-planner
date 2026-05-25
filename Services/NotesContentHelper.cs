using System.Net;
using System.Text.RegularExpressions;
using Zeno.Models;

namespace Zeno.Services;

public static class NotesContentHelper
{
    private static readonly Regex BreakRegex = new("<br\\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ParagraphCloseRegex = new("</p>|</div>|</li>|</h[1-6]>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ParagraphOpenRegex = new("<p[^>]*>|<div[^>]*>|<li[^>]*>|<h[1-6][^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex TagRegex = new("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex EmptyEditorRegex = new("^(?:<div><br></div>|<p><br></p>|<br>|&nbsp;|\\s)*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static void NormalizeWorkspaceNotes(WorkspaceData data)
    {
        if (data.NoteTabs.Count == 0)
        {
            var legacyText = data.NotesText ?? string.Empty;
            data.NoteTabs.Add(new WorkspaceNoteTab
            {
                Title = string.IsNullOrWhiteSpace(legacyText) ? "Заметка 1" : BuildDefaultTitle(legacyText, 1),
                HtmlContent = PlainTextToHtml(legacyText),
                UpdatedAt = DateTime.Now
            });
        }

        foreach (var tab in data.NoteTabs)
        {
            tab.Title = string.IsNullOrWhiteSpace(tab.Title) ? BuildDefaultTitle(HtmlToPlainText(tab.HtmlContent), 1) : tab.Title.Trim();
            tab.HtmlContent = NormalizeHtml(tab.HtmlContent);
            if (tab.UpdatedAt == default)
                tab.UpdatedAt = DateTime.Now;
        }

        if (string.IsNullOrWhiteSpace(data.ActiveNoteTabId) || data.NoteTabs.All(x => x.Id != data.ActiveNoteTabId))
            data.ActiveNoteTabId = data.NoteTabs[0].Id;

        var active = data.NoteTabs.FirstOrDefault(x => x.Id == data.ActiveNoteTabId) ?? data.NoteTabs[0];
        data.NotesText = HtmlToPlainText(active.HtmlContent);
    }

    public static string PlainTextToHtml(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var normalized = text.Replace("\r\n", "\n").Trim();
        var paragraphs = normalized.Split("\n\n", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (paragraphs.Length == 0)
            return $"<p>{WebUtility.HtmlEncode(normalized).Replace("\n", "<br>")}</p>";

        return string.Join(string.Empty, paragraphs.Select(p => $"<p>{WebUtility.HtmlEncode(p).Replace("\n", "<br>")}</p>"));
    }

    public static string HtmlToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var text = html;
        text = BreakRegex.Replace(text, "\n");
        text = ParagraphCloseRegex.Replace(text, "\n");
        text = ParagraphOpenRegex.Replace(text, string.Empty);
        text = TagRegex.Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = text.Replace("\r\n", "\n");
        text = Regex.Replace(text, "\\n{3,}", "\n\n");
        return text.Trim();
    }

    public static string NormalizeHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var trimmed = html.Trim();
        return EmptyEditorRegex.IsMatch(trimmed) ? string.Empty : trimmed;
    }

    public static string BuildDefaultTitle(string? plainText, int fallbackIndex)
    {
        var source = (plainText ?? string.Empty).Replace("\r\n", "\n");
        var firstLine = source.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(firstLine))
            return $"Заметка {fallbackIndex}";

        return firstLine.Length <= 24 ? firstLine : $"{firstLine[..24].TrimEnd()}…";
    }
}

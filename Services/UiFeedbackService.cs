using System.Collections.Concurrent;

namespace Zeno.Services;

public enum ToastKind
{
    Success,
    Info,
    Warning,
    Error
}

public sealed record ToastItem(Guid Id, ToastKind Kind, string Message);

public sealed class ConfirmationRequest
{
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string ConfirmText { get; init; } = "Подтвердить";
    public string CancelText { get; init; } = "Отмена";
    public bool IsDanger { get; init; }
}

public sealed class UiFeedbackService : IDisposable
{
    private readonly List<ToastItem> _toasts = [];
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _toastTokens = new();
    private TaskCompletionSource<bool>? _confirmTcs;

    public event Action? Changed;

    public IReadOnlyList<ToastItem> Toasts => _toasts;
    public ConfirmationRequest? CurrentConfirmation { get; private set; }

    public void ShowSuccess(string message, int durationMs = 2600) => ShowToast(ToastKind.Success, message, durationMs);
    public void ShowInfo(string message, int durationMs = 2400) => ShowToast(ToastKind.Info, message, durationMs);
    public void ShowWarning(string message, int durationMs = 3200) => ShowToast(ToastKind.Warning, message, durationMs);
    public void ShowError(string message, int durationMs = 3600) => ShowToast(ToastKind.Error, message, durationMs);

    public void ShowToast(ToastKind kind, string message, int durationMs = 2800)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        var item = new ToastItem(Guid.NewGuid(), kind, message.Trim());
        _toasts.Add(item);
        NotifyChanged();

        var cts = new CancellationTokenSource();
        _toastTokens[item.Id] = cts;
        _ = AutoDismissAsync(item.Id, durationMs, cts.Token);
    }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText = "Подтвердить", string cancelText = "Отмена", bool isDanger = false)
    {
        if (_confirmTcs is not null)
            return false;

        CurrentConfirmation = new ConfirmationRequest
        {
            Title = title,
            Message = message,
            ConfirmText = string.IsNullOrWhiteSpace(confirmText) ? "Подтвердить" : confirmText,
            CancelText = string.IsNullOrWhiteSpace(cancelText) ? "Отмена" : cancelText,
            IsDanger = isDanger
        };

        _confirmTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        NotifyChanged();
        return await _confirmTcs.Task;
    }

    public void ResolveConfirmation(bool accepted)
    {
        var tcs = _confirmTcs;
        _confirmTcs = null;
        CurrentConfirmation = null;
        tcs?.TrySetResult(accepted);
        NotifyChanged();
    }

    public void DismissToast(Guid id)
    {
        var toast = _toasts.FirstOrDefault(x => x.Id == id);
        if (toast is null)
            return;

        _toasts.Remove(toast);
        if (_toastTokens.TryRemove(id, out var cts))
            cts.Cancel();
        NotifyChanged();
    }

    private async Task AutoDismissAsync(Guid id, int durationMs, CancellationToken token)
    {
        try
        {
            await Task.Delay(Math.Max(1200, durationMs), token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        if (token.IsCancellationRequested)
            return;

        var toast = _toasts.FirstOrDefault(x => x.Id == id);
        if (toast is null)
            return;

        _toasts.Remove(toast);
        _toastTokens.TryRemove(id, out _);
        NotifyChanged();
    }

    private void NotifyChanged() => Changed?.Invoke();

    public void Dispose()
    {
        foreach (var cts in _toastTokens.Values)
            cts.Cancel();
        _toastTokens.Clear();
        _toasts.Clear();
        CurrentConfirmation = null;
        _confirmTcs = null;
    }
}

namespace ClinicaDental.Web.Services;

public enum ToastLevel
{
    Info,
    Success,
    Warning,
    Danger
}

public sealed record ToastMessage(
    Guid Id,
    string Title,
    string Message,
    ToastLevel Level,
    DateTimeOffset CreatedAtUtc);

public sealed class ToastService
{
    private readonly List<ToastMessage> _messages = [];
    private readonly Lock _sync = new();

    public event Action? OnChange;

    public IReadOnlyList<ToastMessage> Messages
    {
        get
        {
            lock (_sync)
            {
                return _messages.ToList();
            }
        }
    }

    public void Show(string title, string message, ToastLevel level = ToastLevel.Info)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        lock (_sync)
        {
            _messages.Add(new ToastMessage(
                Guid.NewGuid(),
                string.IsNullOrWhiteSpace(title) ? level.ToString() : title.Trim(),
                message.Trim(),
                level,
                DateTimeOffset.UtcNow));

            if (_messages.Count > 5)
            {
                _messages.RemoveAt(0);
            }
        }

        OnChange?.Invoke();
    }

    public void ShowSuccess(string title, string message) => Show(title, message, ToastLevel.Success);
    public void ShowWarning(string title, string message) => Show(title, message, ToastLevel.Warning);
    public void ShowError(string title, string message) => Show(title, message, ToastLevel.Danger);

    public void Dismiss(Guid id)
    {
        bool removed;
        lock (_sync)
        {
            removed = _messages.RemoveAll(m => m.Id == id) > 0;
        }

        if (removed)
        {
            OnChange?.Invoke();
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _messages.Clear();
        }

        OnChange?.Invoke();
    }
}

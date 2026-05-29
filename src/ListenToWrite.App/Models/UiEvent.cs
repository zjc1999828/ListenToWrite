namespace ListenToWrite.App.Models;

public sealed record UiEvent(string Type, string Message, object? Payload = null)
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

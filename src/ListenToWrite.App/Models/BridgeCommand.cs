using System.Text.Json;

namespace ListenToWrite.App.Models;

public sealed class BridgeCommand
{
    public string Type { get; set; } = string.Empty;

    public JsonElement? Payload { get; set; }
}

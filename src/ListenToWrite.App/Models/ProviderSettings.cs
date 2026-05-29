namespace ListenToWrite.App.Models;

public sealed class ProviderSettings
{
    public string ProviderName { get; set; } = "openai-compatible";

    public string BaseUrl { get; set; } = "https://api.openai.com/v1";

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gpt-4o-mini-transcribe";

    public string Language { get; set; } = "zh";

    public bool UseMockProvider { get; set; } = true;

    public static ProviderSettings Default() => new();
}

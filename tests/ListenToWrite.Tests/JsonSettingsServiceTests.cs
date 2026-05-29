using ListenToWrite.App.Services.Configuration;

namespace ListenToWrite.Tests;

public sealed class JsonSettingsServiceTests
{
    [Fact]
    public async Task LoadAsync_creates_defaults_when_settings_file_is_missing()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");
        var service = new JsonSettingsService(path);

        var settings = await service.LoadAsync();

        Assert.Equal("openai-compatible", settings.Provider.ProviderName);
        Assert.Equal("https://api.openai.com/v1", settings.Provider.BaseUrl);
        Assert.Equal("gpt-4o-mini-transcribe", settings.Provider.Model);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task SaveAsync_persists_provider_settings()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");
        var service = new JsonSettingsService(path);
        var settings = await service.LoadAsync();
        settings.Provider.UseMockProvider = false;
        settings.Provider.ApiKey = "secret-key";
        settings.Provider.Model = "custom-model";

        await service.SaveAsync(settings);
        var loaded = await service.LoadAsync();

        Assert.False(loaded.Provider.UseMockProvider);
        Assert.Equal("secret-key", loaded.Provider.ApiKey);
        Assert.Equal("custom-model", loaded.Provider.Model);
    }
}

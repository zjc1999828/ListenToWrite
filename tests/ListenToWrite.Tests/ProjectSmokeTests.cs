using ListenToWrite.App.Models;

namespace ListenToWrite.Tests;

public sealed class ProjectSmokeTests
{
    [Fact]
    public void ProviderSettings_default_uses_mock_provider_for_safe_first_run()
    {
        var settings = ProviderSettings.Default();

        Assert.True(settings.UseMockProvider);
        Assert.Equal("gpt-4o-mini-transcribe", settings.Model);
    }
}

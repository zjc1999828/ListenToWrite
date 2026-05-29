using ListenToWrite.App.Models;
using ListenToWrite.App.Services.Export;

namespace ListenToWrite.Tests;

public sealed class TranscriptExportServiceTests
{
    [Fact]
    public async Task ExportAsync_writes_timestamped_utf8_transcript()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "transcript.txt");
        var service = new TranscriptExportService();
        var segments = new[]
        {
            new TranscriptSegment(0, DateTimeOffset.Parse("2026-05-29T10:00:00Z"), "第一段中文。"),
            new TranscriptSegment(1, DateTimeOffset.Parse("2026-05-29T10:00:05Z"), "第二段中文。")
        };

        await service.ExportAsync(path, segments, CancellationToken.None);

        var text = await File.ReadAllTextAsync(path);
        Assert.Contains("第一段中文。", text, StringComparison.Ordinal);
        Assert.Contains("第二段中文。", text, StringComparison.Ordinal);
        var expectedTime = segments[0].Timestamp.ToLocalTime().ToString("HH:mm:ss");
        Assert.Contains($"[{expectedTime}]", text, StringComparison.Ordinal);
    }
}

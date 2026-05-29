using System.Text;
using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Export;

public sealed class TranscriptExportService
{
    public async Task ExportAsync(string path, IEnumerable<TranscriptSegment> segments, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new StringBuilder();
        foreach (var segment in segments.OrderBy(segment => segment.SequenceNumber))
        {
            builder.Append('[')
                .Append(segment.Timestamp.ToLocalTime().ToString("HH:mm:ss"))
                .Append("] ")
                .AppendLine(segment.Text);
        }

        await File.WriteAllTextAsync(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
    }
}

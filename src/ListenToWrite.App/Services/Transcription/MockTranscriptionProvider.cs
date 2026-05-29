using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Transcription;

public sealed class MockTranscriptionProvider : ITranscriptionProvider
{
    public async Task<TranscriptionResult> TranscribeAsync(TranscriptionRequest request, ProviderSettings settings, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        await Task.Delay(420, cancellationToken);
        var text = $"模拟转写片段 {request.Chunk.SequenceNumber + 1}：这里会显示电脑输出音频识别出的中文内容。";
        return new TranscriptionResult(request.Chunk.SequenceNumber, text, "mock", DateTimeOffset.UtcNow - startedAt);
    }
}

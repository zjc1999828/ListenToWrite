using ListenToWrite.App.Models;
using ListenToWrite.App.Services.Audio;

namespace ListenToWrite.App.Services.Transcription;

public sealed class TranscriptionOrchestrator
{
    private readonly ITranscriptionProvider _provider;
    private readonly ProviderSettings _settings;
    private readonly int _maxAttempts;
    private readonly SemaphoreSlim _processingGate = new(1, 1);

    public TranscriptionOrchestrator(ITranscriptionProvider provider, ProviderSettings settings, int maxAttempts = 2)
    {
        _provider = provider;
        _settings = settings;
        _maxAttempts = Math.Max(1, maxAttempts);
    }

    public event EventHandler<UiEvent>? UiEventEmitted;

    public async Task ProcessChunkAsync(AudioChunk chunk, CancellationToken cancellationToken)
    {
        await _processingGate.WaitAsync(cancellationToken);
        try
        {
            UiEventEmitted?.Invoke(this, new UiEvent("level", string.Empty, new { chunk.SequenceNumber, chunk.PeakLevel }));

            if (chunk.IsSilent)
            {
                UiEventEmitted?.Invoke(this, new UiEvent("warning", "检测到静音片段，已跳过。", new { chunk.SequenceNumber }));
                return;
            }

            UiEventEmitted?.Invoke(this, new UiEvent("transcribing", $"正在转写片段 {chunk.SequenceNumber + 1}...", new { chunk.SequenceNumber }));

            for (var attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                try
                {
                    var request = new TranscriptionRequest(chunk, _settings.Language);
                    var result = await _provider.TranscribeAsync(request, _settings, cancellationToken);
                    UiEventEmitted?.Invoke(this, new UiEvent("transcript", result.Text, new
                    {
                        result.SequenceNumber,
                        result.ProviderName,
                        latencyMs = (int)result.Latency.TotalMilliseconds,
                        chunk.StartedAt
                    }));
                    return;
                }
                catch (Exception ex) when (attempt < _maxAttempts && !cancellationToken.IsCancellationRequested)
                {
                    UiEventEmitted?.Invoke(this, new UiEvent("warning", $"转写失败，正在重试 ({attempt}/{_maxAttempts})：{ex.Message}", new { chunk.SequenceNumber }));
                    await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt), cancellationToken);
                }
                catch (Exception ex)
                {
                    UiEventEmitted?.Invoke(this, new UiEvent("error", $"片段 {chunk.SequenceNumber + 1} 转写失败：{ex.Message}", new { chunk.SequenceNumber }));
                    return;
                }
            }
        }
        finally
        {
            _processingGate.Release();
        }
    }
}

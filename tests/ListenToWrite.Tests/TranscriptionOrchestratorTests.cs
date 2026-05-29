using ListenToWrite.App.Models;
using ListenToWrite.App.Services.Audio;
using ListenToWrite.App.Services.Transcription;

namespace ListenToWrite.Tests;

public sealed class TranscriptionOrchestratorTests
{
    [Fact]
    public async Task ProcessChunkAsync_skips_silent_chunks()
    {
        var provider = new RecordingProvider();
        var orchestrator = new TranscriptionOrchestrator(provider, ProviderSettings.Default());
        var events = new List<UiEvent>();
        orchestrator.UiEventEmitted += (_, uiEvent) => events.Add(uiEvent);

        await orchestrator.ProcessChunkAsync(CreateChunk(0, silent: true), CancellationToken.None);

        Assert.Empty(provider.Requests);
        Assert.Contains(events, uiEvent => uiEvent.Type == "warning");
    }

    [Fact]
    public async Task ProcessChunkAsync_emits_transcript_for_non_silent_chunk()
    {
        var provider = new RecordingProvider();
        var orchestrator = new TranscriptionOrchestrator(provider, ProviderSettings.Default());
        var events = new List<UiEvent>();
        orchestrator.UiEventEmitted += (_, uiEvent) => events.Add(uiEvent);

        await orchestrator.ProcessChunkAsync(CreateChunk(7, silent: false), CancellationToken.None);

        Assert.Single(provider.Requests);
        var transcript = Assert.Single(events.Where(uiEvent => uiEvent.Type == "transcript"));
        Assert.Contains("片段 7", transcript.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessChunkAsync_emits_error_when_provider_fails()
    {
        var provider = new RecordingProvider { ShouldFail = true };
        var orchestrator = new TranscriptionOrchestrator(provider, ProviderSettings.Default(), maxAttempts: 1);
        var events = new List<UiEvent>();
        orchestrator.UiEventEmitted += (_, uiEvent) => events.Add(uiEvent);

        await orchestrator.ProcessChunkAsync(CreateChunk(3, silent: false), CancellationToken.None);

        Assert.Contains(events, uiEvent => uiEvent.Type == "error");
    }

    private static AudioChunk CreateChunk(long sequence, bool silent)
    {
        var format = new WaveFormatInfo(16_000, 16, 1, 1);
        return new AudioChunk(sequence, [1, 2, 3, 4], [82, 73, 70, 70], format, silent ? 0 : 0.5, silent, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(1));
    }

    private sealed class RecordingProvider : ITranscriptionProvider
    {
        public List<TranscriptionRequest> Requests { get; } = [];

        public bool ShouldFail { get; init; }

        public Task<TranscriptionResult> TranscribeAsync(TranscriptionRequest request, ProviderSettings settings, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (ShouldFail)
            {
                throw new InvalidOperationException("provider failed");
            }

            return Task.FromResult(new TranscriptionResult(request.Chunk.SequenceNumber, $"这是片段 {request.Chunk.SequenceNumber}", "test", TimeSpan.FromMilliseconds(12)));
        }
    }
}

using ListenToWrite.App.Models;
using NAudio.Wave;

namespace ListenToWrite.App.Services.Audio;

public sealed class NAudioLoopbackCaptureService : ISystemAudioCapture
{
    private readonly TimeSpan _chunkDuration;
    private readonly double _silenceThreshold;
    private WasapiLoopbackCapture? _capture;
    private AudioChunker? _chunker;

    public NAudioLoopbackCaptureService(TimeSpan chunkDuration, double silenceThreshold)
    {
        _chunkDuration = chunkDuration;
        _silenceThreshold = silenceThreshold;
    }

    public event EventHandler<AudioChunk>? ChunkReady;

    public event EventHandler<double>? LevelChanged;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_capture is not null)
        {
            return Task.CompletedTask;
        }

        _capture = new WasapiLoopbackCapture();
        var waveFormat = _capture.WaveFormat;
        var formatTag = waveFormat.Encoding == WaveFormatEncoding.IeeeFloat ? 3 : 1;
        var format = new WaveFormatInfo(waveFormat.SampleRate, waveFormat.BitsPerSample, waveFormat.Channels, formatTag);
        _chunker = new AudioChunker(format, _chunkDuration, _silenceThreshold);

        _capture.DataAvailable += OnDataAvailable;
        _capture.RecordingStopped += (_, _) => DisposeCapture();
        _capture.StartRecording();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        _capture?.StopRecording();
        DisposeCapture();
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs args)
    {
        if (_chunker is null || args.BytesRecorded == 0)
        {
            return;
        }

        var bytes = args.Buffer.Take(args.BytesRecorded).ToArray();
        foreach (var chunk in _chunker.Append(bytes, DateTimeOffset.UtcNow))
        {
            LevelChanged?.Invoke(this, chunk.PeakLevel);
            ChunkReady?.Invoke(this, chunk);
        }
    }

    private void DisposeCapture()
    {
        if (_capture is null)
        {
            return;
        }

        _capture.DataAvailable -= OnDataAvailable;
        _capture.Dispose();
        _capture = null;
        _chunker = null;
    }
}

namespace ListenToWrite.App.Services.Audio;

public interface ISystemAudioCapture : IAsyncDisposable
{
    event EventHandler<AudioChunk>? ChunkReady;

    event EventHandler<double>? LevelChanged;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}

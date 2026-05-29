using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Transcription;

public interface ITranscriptionProvider
{
    Task<TranscriptionResult> TranscribeAsync(TranscriptionRequest request, ProviderSettings settings, CancellationToken cancellationToken);
}

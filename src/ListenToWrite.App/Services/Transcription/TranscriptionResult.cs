namespace ListenToWrite.App.Services.Transcription;

public sealed record TranscriptionResult(long SequenceNumber, string Text, string ProviderName, TimeSpan Latency);

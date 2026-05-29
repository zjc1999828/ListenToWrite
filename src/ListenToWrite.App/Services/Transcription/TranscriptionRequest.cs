using ListenToWrite.App.Services.Audio;

namespace ListenToWrite.App.Services.Transcription;

public sealed record TranscriptionRequest(AudioChunk Chunk, string Language);

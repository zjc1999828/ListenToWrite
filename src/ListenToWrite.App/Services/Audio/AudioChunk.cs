using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Audio;

public sealed record AudioChunk(
    long SequenceNumber,
    byte[] PcmBytes,
    byte[] WavBytes,
    WaveFormatInfo Format,
    double PeakLevel,
    bool IsSilent,
    DateTimeOffset StartedAt,
    TimeSpan Duration);

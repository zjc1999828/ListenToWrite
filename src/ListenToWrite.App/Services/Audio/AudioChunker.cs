using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Audio;

public sealed class AudioChunker
{
    private readonly List<byte> _buffer = [];
    private readonly WaveFormatInfo _format;
    private readonly int _bytesPerChunk;
    private readonly double _silenceThreshold;
    private long _nextSequenceNumber;

    public AudioChunker(WaveFormatInfo format, TimeSpan chunkDuration, double silenceThreshold)
    {
        _format = format;
        _bytesPerChunk = Math.Max(format.BlockAlign, (int)(format.AverageBytesPerSecond * chunkDuration.TotalSeconds));
        _silenceThreshold = silenceThreshold;
    }

    public IReadOnlyList<AudioChunk> Append(byte[] pcmBytes, DateTimeOffset receivedAt)
    {
        _buffer.AddRange(pcmBytes);
        var chunks = new List<AudioChunk>();

        while (_buffer.Count >= _bytesPerChunk)
        {
            var chunkBytes = _buffer.GetRange(0, _bytesPerChunk).ToArray();
            _buffer.RemoveRange(0, _bytesPerChunk);

            var peak = CalculatePeak(chunkBytes, _format);
            var duration = TimeSpan.FromSeconds((double)chunkBytes.Length / _format.AverageBytesPerSecond);
            chunks.Add(new AudioChunk(
                _nextSequenceNumber++,
                chunkBytes,
                WavEncoder.Encode(chunkBytes, _format),
                _format,
                peak,
                peak < _silenceThreshold,
                receivedAt - duration,
                duration));
        }

        return chunks;
    }

    private static double CalculatePeak(byte[] pcmBytes, WaveFormatInfo format)
    {
        if (pcmBytes.Length == 0)
        {
            return 0;
        }

        if (format.BitsPerSample == 16)
        {
            var peak = 0;
            for (var i = 0; i + 1 < pcmBytes.Length; i += 2)
            {
                peak = Math.Max(peak, Math.Abs(BitConverter.ToInt16(pcmBytes, i)));
            }

            return peak / 32768.0;
        }

        if (format.BitsPerSample == 32 && format.AudioFormatTag == 3)
        {
            var peak = 0.0;
            for (var i = 0; i + 3 < pcmBytes.Length; i += 4)
            {
                peak = Math.Max(peak, Math.Abs(BitConverter.ToSingle(pcmBytes, i)));
            }

            return Math.Min(1.0, peak);
        }

        return pcmBytes.Max(value => Math.Abs(value - 128)) / 128.0;
    }
}

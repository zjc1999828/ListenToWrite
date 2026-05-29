using ListenToWrite.App.Models;
using ListenToWrite.App.Services.Audio;

namespace ListenToWrite.Tests;

public sealed class AudioChunkerTests
{
    [Fact]
    public void Append_returns_one_chunk_after_configured_duration()
    {
        var format = new WaveFormatInfo(16_000, 16, 1, 1);
        var chunker = new AudioChunker(format, TimeSpan.FromSeconds(1), 0.01);
        var pcm = CreatePcm16(16_000, amplitude: 8_000);

        var chunks = chunker.Append(pcm, DateTimeOffset.UtcNow);

        var chunk = Assert.Single(chunks);
        Assert.Equal(0, chunk.SequenceNumber);
        Assert.False(chunk.IsSilent);
        Assert.True(chunk.WavBytes.Length > pcm.Length);
    }

    [Fact]
    public void Append_marks_low_volume_chunk_as_silent()
    {
        var format = new WaveFormatInfo(16_000, 16, 1, 1);
        var chunker = new AudioChunker(format, TimeSpan.FromSeconds(1), 0.2);
        var pcm = CreatePcm16(16_000, amplitude: 100);

        var chunk = Assert.Single(chunker.Append(pcm, DateTimeOffset.UtcNow));

        Assert.True(chunk.IsSilent);
        Assert.True(chunk.PeakLevel < 0.2);
    }

    [Fact]
    public void Append_increments_sequence_numbers()
    {
        var format = new WaveFormatInfo(8_000, 16, 1, 1);
        var chunker = new AudioChunker(format, TimeSpan.FromSeconds(1), 0.01);
        var pcm = CreatePcm16(16_000, amplitude: 7_000);

        var chunks = chunker.Append(pcm, DateTimeOffset.UtcNow);

        Assert.Equal([0L, 1L], chunks.Select(chunk => chunk.SequenceNumber).ToArray());
    }

    private static byte[] CreatePcm16(int sampleCount, short amplitude)
    {
        var bytes = new byte[sampleCount * sizeof(short)];
        for (var i = 0; i < sampleCount; i++)
        {
            var value = (short)(i % 2 == 0 ? amplitude : -amplitude);
            BitConverter.GetBytes(value).CopyTo(bytes, i * sizeof(short));
        }

        return bytes;
    }
}

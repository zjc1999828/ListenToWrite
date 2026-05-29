using System.Text;
using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Audio;

public static class WavEncoder
{
    public static byte[] Encode(byte[] pcmBytes, WaveFormatInfo format)
    {
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);

        writer.Write("RIFF"u8.ToArray());
        writer.Write(36 + pcmBytes.Length);
        writer.Write("WAVE"u8.ToArray());
        writer.Write("fmt "u8.ToArray());
        writer.Write(16);
        writer.Write((short)format.AudioFormatTag);
        writer.Write((short)format.Channels);
        writer.Write(format.SampleRate);
        writer.Write(format.AverageBytesPerSecond);
        writer.Write((short)format.BlockAlign);
        writer.Write((short)format.BitsPerSample);
        writer.Write("data"u8.ToArray());
        writer.Write(pcmBytes.Length);
        writer.Write(pcmBytes);

        writer.Flush();
        return output.ToArray();
    }
}

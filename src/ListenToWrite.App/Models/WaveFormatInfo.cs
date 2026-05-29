namespace ListenToWrite.App.Models;

public sealed record WaveFormatInfo(int SampleRate, int BitsPerSample, int Channels, int AudioFormatTag)
{
    public int BlockAlign => Channels * BitsPerSample / 8;

    public int AverageBytesPerSecond => SampleRate * BlockAlign;
}

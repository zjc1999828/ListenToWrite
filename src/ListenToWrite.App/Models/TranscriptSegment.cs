namespace ListenToWrite.App.Models;

public sealed record TranscriptSegment(long SequenceNumber, DateTimeOffset Timestamp, string Text);

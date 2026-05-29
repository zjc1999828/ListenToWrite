namespace ListenToWrite.App.Models;

public sealed class AppSettings
{
    public ProviderSettings Provider { get; set; } = ProviderSettings.Default();

    public int ChunkSeconds { get; set; } = 5;

    public double SilenceThreshold { get; set; } = 0.015;

    public string ExportDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "ListenToWrite");
}

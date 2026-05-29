using System.Text.Json;
using System.Windows;
using ListenToWrite.App.Models;
using ListenToWrite.App.Services.Audio;
using ListenToWrite.App.Services.Configuration;
using ListenToWrite.App.Services.Export;
using ListenToWrite.App.Services.Transcription;
using Microsoft.Web.WebView2.Core;

namespace ListenToWrite.App;

public partial class MainWindow : Window
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ISettingsService _settingsService = new JsonSettingsService();
    private readonly TranscriptExportService _exportService = new();
    private readonly List<TranscriptSegment> _segments = [];
    private AppSettings _settings = new();
    private ISystemAudioCapture? _capture;
    private TranscriptionOrchestrator? _orchestrator;
    private CancellationTokenSource? _listeningCts;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Closing += async (_, _) => await StopListeningAsync();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _settings = await _settingsService.LoadAsync();
        await Browser.EnsureCoreWebView2Async();
        Browser.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
        var indexPath = Path.Combine(AppContext.BaseDirectory, "Web", "index.html");
        Browser.CoreWebView2.Navigate(new Uri(indexPath).AbsoluteUri);
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var command = JsonSerializer.Deserialize<BridgeCommand>(e.WebMessageAsJson, JsonOptions);
            if (command is null)
            {
                return;
            }

            await HandleCommandAsync(command);
        }
        catch (Exception ex)
        {
            PostEvent(new UiEvent("error", ex.Message));
        }
    }

    private async Task HandleCommandAsync(BridgeCommand command)
    {
        switch (command.Type)
        {
            case "loadSettings":
                _settings = await _settingsService.LoadAsync();
                PostEvent(new UiEvent("settings", "设置已加载。", _settings));
                break;
            case "saveSettings":
                SaveSettingsFromPayload(command.Payload);
                await _settingsService.SaveAsync(_settings);
                PostEvent(new UiEvent("settings", "设置已保存。", _settings));
                break;
            case "startListening":
                await StartListeningAsync();
                break;
            case "stopListening":
                await StopListeningAsync();
                break;
            case "clearTranscript":
                _segments.Clear();
                PostEvent(new UiEvent("cleared", "转写内容已清空。"));
                break;
            case "exportTranscript":
                await ExportTranscriptAsync();
                break;
            case "testProvider":
                await TestProviderAsync();
                break;
            default:
                PostEvent(new UiEvent("warning", $"未知命令：{command.Type}"));
                break;
        }
    }

    private async Task StartListeningAsync()
    {
        if (_capture is not null)
        {
            return;
        }

        _listeningCts = new CancellationTokenSource();
        _capture = new NAudioLoopbackCaptureService(TimeSpan.FromSeconds(_settings.ChunkSeconds), _settings.SilenceThreshold);
        _orchestrator = CreateOrchestrator();
        _orchestrator.UiEventEmitted += OnUiEventEmitted;
        _capture.ChunkReady += OnChunkReady;
        _capture.LevelChanged += (_, level) => PostEvent(new UiEvent("level", string.Empty, new { peakLevel = level }));

        await _capture.StartAsync(_listeningCts.Token);
        PostEvent(new UiEvent("status", "正在监听电脑输出音频。", new { listening = true }));
    }

    private async Task StopListeningAsync()
    {
        _listeningCts?.Cancel();

        if (_capture is not null)
        {
            _capture.ChunkReady -= OnChunkReady;
            await _capture.StopAsync();
            await _capture.DisposeAsync();
            _capture = null;
        }

        if (_orchestrator is not null)
        {
            _orchestrator.UiEventEmitted -= OnUiEventEmitted;
            _orchestrator = null;
        }

        _listeningCts?.Dispose();
        _listeningCts = null;
        PostEvent(new UiEvent("status", "已暂停监听。", new { listening = false }));
    }

    private async void OnChunkReady(object? sender, AudioChunk chunk)
    {
        if (_orchestrator is null || _listeningCts is null)
        {
            return;
        }

        await _orchestrator.ProcessChunkAsync(chunk, _listeningCts.Token);
    }

    private void OnUiEventEmitted(object? sender, UiEvent uiEvent)
    {
        if (uiEvent.Type == "transcript")
        {
            _segments.Add(new TranscriptSegment(
                GetSequenceNumber(uiEvent.Payload),
                DateTimeOffset.UtcNow,
                uiEvent.Message));
        }

        PostEvent(uiEvent);
    }

    private TranscriptionOrchestrator CreateOrchestrator()
    {
        ITranscriptionProvider provider = _settings.Provider.UseMockProvider
            ? new MockTranscriptionProvider()
            : new OpenAiCompatibleTranscriptionProvider();

        return new TranscriptionOrchestrator(provider, _settings.Provider);
    }

    private async Task TestProviderAsync()
    {
        ITranscriptionProvider provider = _settings.Provider.UseMockProvider
            ? new MockTranscriptionProvider()
            : new OpenAiCompatibleTranscriptionProvider();
        var format = new WaveFormatInfo(16_000, 16, 1, 1);
        var chunk = new AudioChunk(0, new byte[32_000], Services.Audio.WavEncoder.Encode(new byte[32_000], format), format, 0.2, false, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(1));
        var result = await provider.TranscribeAsync(new TranscriptionRequest(chunk, _settings.Provider.Language), _settings.Provider, CancellationToken.None);
        PostEvent(new UiEvent("status", $"Provider 测试成功：{result.Text}", new { provider = result.ProviderName }));
    }

    private async Task ExportTranscriptAsync()
    {
        var path = Path.Combine(_settings.ExportDirectory, $"ListenToWrite-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.txt");
        await _exportService.ExportAsync(path, _segments);
        PostEvent(new UiEvent("exported", $"已导出到 {path}", new { path }));
    }

    private void SaveSettingsFromPayload(JsonElement? payload)
    {
        if (payload is null)
        {
            return;
        }

        var settings = payload.Value.Deserialize<AppSettings>(JsonOptions);
        if (settings is not null)
        {
            _settings = settings;
        }
    }

    private void PostEvent(UiEvent uiEvent)
    {
        Dispatcher.Invoke(() =>
        {
            if (Browser.CoreWebView2 is null)
            {
                return;
            }

            var json = JsonSerializer.Serialize(uiEvent, JsonOptions);
            Browser.CoreWebView2.PostWebMessageAsJson(json);
        });
    }

    private static long GetSequenceNumber(object? payload)
    {
        if (payload is null)
        {
            return 0;
        }

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("sequenceNumber", out var sequence)
            ? sequence.GetInt64()
            : 0;
    }
}

using System.Net.Http.Headers;
using System.Net.Http;
using System.Text.Json;
using ListenToWrite.App.Models;

namespace ListenToWrite.App.Services.Transcription;

public sealed class OpenAiCompatibleTranscriptionProvider : ITranscriptionProvider
{
    private readonly HttpClient _httpClient;

    public OpenAiCompatibleTranscriptionProvider(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
    }

    public async Task<TranscriptionResult> TranscribeAsync(TranscriptionRequest request, ProviderSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            throw new InvalidOperationException("请先填写 API Key，或启用模拟 Provider。");
        }

        var startedAt = DateTimeOffset.UtcNow;
        using var form = new MultipartFormDataContent();
        using var audio = new ByteArrayContent(request.Chunk.WavBytes);
        audio.Headers.ContentType = MediaTypeHeaderValue.Parse("audio/wav");
        form.Add(audio, "file", $"chunk-{request.Chunk.SequenceNumber:D6}.wav");
        form.Add(new StringContent(settings.Model), "model");

        if (!string.IsNullOrWhiteSpace(settings.Language))
        {
            form.Add(new StringContent(settings.Language), "language");
        }

        form.Add(new StringContent("json"), "response_format");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(settings.BaseUrl))
        {
            Content = form
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"转写服务返回错误 {(int)response.StatusCode}: {body}");
        }

        using var document = JsonDocument.Parse(body);
        var text = document.RootElement.TryGetProperty("text", out var textElement)
            ? textElement.GetString() ?? string.Empty
            : body;

        return new TranscriptionResult(request.Chunk.SequenceNumber, text.Trim(), settings.ProviderName, DateTimeOffset.UtcNow - startedAt);
    }

    private static string BuildEndpoint(string baseUrl)
    {
        var trimmed = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.openai.com/v1" : baseUrl.TrimEnd('/');
        return $"{trimmed}/audio/transcriptions";
    }
}

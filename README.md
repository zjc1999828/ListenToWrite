# ListenToWrite

ListenToWrite is a Windows desktop tool that captures the computer's output audio and turns it into near-real-time Chinese text.

## What It Builds

- WPF desktop shell with a WebView2 frontend.
- Windows loopback audio capture through NAudio.
- Five-second audio chunking with silence detection.
- Configurable cloud transcription provider layer.
- OpenAI-compatible provider plus a mock provider for safe first run.
- Studio-style frontend with live transcript, level meter, provider settings, export, and activity timeline.

## Requirements

- Windows 10 or later.
- .NET 8 SDK.
- Microsoft Edge WebView2 Runtime.

## Run

```powershell
dotnet restore
dotnet test
dotnet run --project src/ListenToWrite.App/ListenToWrite.App.csproj
```

The app starts with the mock provider enabled, so you can test the interface before adding an API key.

## Configure Cloud Transcription

Open the settings panel in the app:

- Disable `使用模拟 Provider`.
- Set `Base URL`, for example `https://api.openai.com/v1`.
- Set your API key.
- Set a transcription model, for example `gpt-4o-mini-transcribe`.
- Keep `Language` as `zh` for Chinese transcription.

Audio chunks are sent to the configured provider when mock mode is disabled. API keys are stored locally in the user's app data settings file and are not hardcoded in source.

## Notes

This first version uses provider-neutral chunked transcription rather than a vendor-specific realtime socket protocol. That keeps the app easy to extend for other cloud providers later.

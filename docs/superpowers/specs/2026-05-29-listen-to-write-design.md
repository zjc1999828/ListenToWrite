# ListenToWrite Design

## Goal

Build a Windows desktop tool that listens to the computer's output audio and converts it into Chinese text with a polished frontend interface. The first version should use cloud transcription through a configurable provider layer, while keeping the system audio capture, transcription workflow, and UI independent from any single vendor.

## Scope

The application will run as a Windows desktop app. It will capture system output audio through Windows loopback audio, split the stream into short chunks, send those chunks to a configured cloud transcription provider, and append the returned Chinese text to the UI in near real time.

The first implementation will focus on:

- Capturing speaker/output audio from the current Windows default output device.
- Near-real-time transcription using short audio chunks.
- A configurable provider interface with an initial OpenAI-compatible provider.
- A modern desktop UI with status, controls, transcript display, and provider settings.
- Local-only configuration storage for provider settings and API keys.
- Basic export and clear actions for generated transcript text.

Out of scope for the first version:

- True vendor-specific bidirectional streaming transcription protocols.
- Speaker diarization.
- Translation into other languages.
- Advanced audio source routing across multiple output devices.
- Production installer signing and auto-update.

## Recommended Stack

Use .NET 8 with WPF as the Windows shell, WebView2 for the frontend interface, and NAudio for Windows loopback audio capture.

This gives the app strong Windows audio support while allowing the UI to be built with HTML, CSS, and JavaScript. The WebView2 layer should remain presentation-focused, while the C# layer owns audio capture, chunking, provider calls, configuration, and event delivery.

## Architecture

The system is split into five main areas:

- `Desktop Shell`: WPF application host, window lifecycle, WebView2 initialization, and bridge registration.
- `Frontend UI`: WebView2 HTML/CSS/JS interface for controls, transcript, status, settings, and visual feedback.
- `Audio Capture`: NAudio loopback capture from the default output device, PCM buffering, silence-aware chunking, and WAV encoding.
- `Transcription Core`: chunk queue, ordering, retry policy, provider selection, and transcript event aggregation.
- `Provider Layer`: a common transcription interface with provider-specific implementations and configuration.

The boundaries should stay narrow. UI calls C# commands such as start, stop, clear, export, save settings, and test provider. C# sends UI events such as capture started, chunk created, transcribing, transcript received, warning, and error.

## Data Flow

1. User opens the app and configures a cloud transcription provider.
2. User clicks `Start Listening`.
3. The C# audio service starts Windows loopback capture for the default output device.
4. Audio samples are buffered and split into chunks, defaulting to about 5 seconds per chunk.
5. Chunks with meaningful audio are WAV encoded and submitted to the transcription queue.
6. The active provider receives each chunk and returns Chinese transcript text.
7. The transcription core preserves chunk order and emits transcript events to the UI.
8. The UI appends text to the live transcript and updates status indicators.
9. User can pause listening, clear the transcript, or export text.

## Near-Real-Time Strategy

The first version will use chunked transcription rather than a vendor-specific realtime socket protocol. The default chunk duration should be 5 seconds, configurable later if needed. This approach is provider-neutral and easier to test.

To keep output stable:

- Keep request concurrency low, initially one active transcription request at a time.
- Track every chunk with a monotonically increasing sequence number.
- Append transcript only after earlier chunks are complete.
- Skip chunks that are silent or below a conservative volume threshold.
- Surface provider/network failures in the UI and retry transient errors with a small backoff.

## Provider Interface

Define a transcription provider abstraction that accepts encoded audio bytes and returns transcript text plus lightweight metadata.

The initial implementation should be OpenAI-compatible, configured through:

- Provider name.
- Base URL.
- API key.
- Model name.
- Optional language hint, defaulting to Chinese.

This leaves room for additional domestic cloud providers later without changing the audio capture or UI layers.

## Configuration And Privacy

Configuration should be stored locally under the user's app data directory. API keys must not be hardcoded in source files. The UI should clearly display the selected provider and explain that audio chunks are sent to that configured cloud service.

For the first version, local config file storage is acceptable. If practical during implementation, use Windows user-scoped protected storage for API keys; otherwise keep the configuration path clear and avoid logging secrets.

## UI Direction

The frontend should feel like a focused audio workstation rather than a generic dashboard. Use a refined dark studio aesthetic with warm accent colors, animated level meters, a live transcript panel, and compact controls.

Key screens and components:

- Main listening screen with start/pause button, current provider, connection status, and audio level visualization.
- Live transcript panel with timestamped segments and a comfortable reading layout for Chinese text.
- Settings panel for provider base URL, API key, model, and language hint.
- Small activity timeline showing capture, upload, transcription, retry, and error states.
- Export action for saving transcript text locally.

Accessibility requirements:

- Keyboard-accessible controls.
- Clear status text in addition to color indicators.
- Sufficient contrast for transcript reading.
- No motion that blocks usability.

## Error Handling

The app should handle:

- No output device available.
- Audio capture start failure.
- Silent audio or no meaningful signal.
- Missing provider settings.
- Invalid API key.
- Provider rate limits or network timeouts.
- Failed chunk transcription.

Failures should not crash the app. The UI should show actionable messages, preserve already generated transcript text, and allow the user to retry after fixing settings.

## Testing Strategy

Automated tests should cover:

- Audio chunk sequencing and ordering.
- Silence detection decisions.
- Provider interface behavior using a mock provider.
- Retry behavior for transient provider failures.
- Transcript aggregation and append ordering.
- Configuration serialization without leaking API keys to logs.

Manual verification should cover:

- Play Chinese audio on Windows and confirm the app captures output audio.
- Confirm near-real-time text appears while audio is playing.
- Confirm pause/resume works.
- Confirm provider setting validation works.
- Confirm transcript clear and export actions work.

## Implementation Notes

The first working version can scaffold the WPF/WebView2 app, then add a mock transcription provider before connecting the real cloud provider. This lets the frontend and event pipeline be verified before cloud credentials are required.

Prefer simple, explicit module boundaries over early abstraction. The provider layer should be extensible, but the first version should avoid building a marketplace or complex plugin system.

## Open Questions Resolved

- Transcription mode: cloud API.
- App form: Windows desktop app.
- Provider strategy: configurable provider interface.
- UX mode: near-real-time chunked transcription.
- Visual companion: declined; design continues text-only.

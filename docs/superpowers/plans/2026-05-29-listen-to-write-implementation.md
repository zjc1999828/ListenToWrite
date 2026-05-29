# ListenToWrite Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows desktop app that captures system output audio, sends short chunks to a configurable cloud transcription provider, and displays near-real-time Chinese transcript text in a polished WebView2 interface.

**Architecture:** Use a WPF desktop shell with WebView2 for the UI, NAudio for Windows loopback capture, and a small transcription core that queues audio chunks through a provider abstraction. Start with an OpenAI-compatible provider and a mock provider so the app can run without credentials.

**Tech Stack:** .NET 8, WPF, WebView2, NAudio, C# services, HTML/CSS/JavaScript frontend, xUnit tests.

---

## File Structure

- Create `ListenToWrite.sln`: solution file for app and test projects.
- Create `src/ListenToWrite.App/ListenToWrite.App.csproj`: WPF app project with WebView2 and NAudio dependencies.
- Create `src/ListenToWrite.App/App.xaml` and `src/ListenToWrite.App/App.xaml.cs`: WPF app startup.
- Create `src/ListenToWrite.App/MainWindow.xaml` and `src/ListenToWrite.App/MainWindow.xaml.cs`: host WebView2 and bridge frontend messages to C# services.
- Create `src/ListenToWrite.App/Models/*.cs`: shared records for settings, audio chunks, transcript segments, UI events, and bridge commands.
- Create `src/ListenToWrite.App/Services/Audio/*.cs`: loopback capture, chunking, silence detection, and WAV encoding.
- Create `src/ListenToWrite.App/Services/Transcription/*.cs`: provider abstraction, mock provider, OpenAI-compatible provider, and orchestrator.
- Create `src/ListenToWrite.App/Services/Configuration/*.cs`: local settings persistence.
- Create `src/ListenToWrite.App/Services/Export/*.cs`: transcript export.
- Create `src/ListenToWrite.App/Web/index.html`, `styles.css`, and `app.js`: polished studio-style frontend.
- Create `tests/ListenToWrite.Tests/ListenToWrite.Tests.csproj`: xUnit test project.
- Create focused tests under `tests/ListenToWrite.Tests`: audio chunking, provider request construction, settings persistence, and transcript ordering.

## Task 1: Project Skeleton

**Files:**
- Create: `ListenToWrite.sln`
- Create: `src/ListenToWrite.App/ListenToWrite.App.csproj`
- Create: `src/ListenToWrite.App/App.xaml`
- Create: `src/ListenToWrite.App/App.xaml.cs`
- Create: `src/ListenToWrite.App/MainWindow.xaml`
- Create: `src/ListenToWrite.App/MainWindow.xaml.cs`
- Create: `tests/ListenToWrite.Tests/ListenToWrite.Tests.csproj`

- [ ] **Step 1: Create the solution and project files**

Use SDK-style .NET 8 WPF project files. Add NuGet references for `Microsoft.Web.WebView2`, `NAudio`, `xunit`, and `Microsoft.NET.Test.Sdk`.

- [ ] **Step 2: Create the empty WPF shell**

Create a `MainWindow` that hosts a `WebView2` control and loads `Web/index.html` from the app directory.

- [ ] **Step 3: Add a smoke test**

Create `ProjectSmokeTests` that verifies the app assembly can load the core model types.

- [ ] **Step 4: Run verification**

Run: `dotnet test`

Expected: the smoke test passes when .NET 8 SDK is available.

- [ ] **Step 5: Commit**

Run:

```bash
git add ListenToWrite.sln src tests
git commit -m "chore: scaffold ListenToWrite desktop app"
```

## Task 2: Core Models And Configuration

**Files:**
- Create: `src/ListenToWrite.App/Models/AppSettings.cs`
- Create: `src/ListenToWrite.App/Models/ProviderSettings.cs`
- Create: `src/ListenToWrite.App/Models/TranscriptSegment.cs`
- Create: `src/ListenToWrite.App/Models/UiEvent.cs`
- Create: `src/ListenToWrite.App/Services/Configuration/ISettingsService.cs`
- Create: `src/ListenToWrite.App/Services/Configuration/JsonSettingsService.cs`
- Create: `tests/ListenToWrite.Tests/JsonSettingsServiceTests.cs`

- [ ] **Step 1: Write failing settings tests**

Test that defaults are created when no file exists, settings are saved and loaded, and serialized output does not include unrelated runtime state.

- [ ] **Step 2: Implement models and settings service**

Store configuration under `%APPDATA%/ListenToWrite/settings.json` by default, with an injectable path for tests.

- [ ] **Step 3: Run verification**

Run: `dotnet test --filter JsonSettingsServiceTests`

Expected: all settings tests pass.

- [ ] **Step 4: Commit**

Run:

```bash
git add src/ListenToWrite.App/Models src/ListenToWrite.App/Services/Configuration tests/ListenToWrite.Tests/JsonSettingsServiceTests.cs
git commit -m "feat: add local settings persistence"
```

## Task 3: Audio Chunking And Encoding

**Files:**
- Create: `src/ListenToWrite.App/Services/Audio/AudioChunk.cs`
- Create: `src/ListenToWrite.App/Services/Audio/AudioChunker.cs`
- Create: `src/ListenToWrite.App/Services/Audio/WavEncoder.cs`
- Create: `src/ListenToWrite.App/Services/Audio/ISystemAudioCapture.cs`
- Create: `src/ListenToWrite.App/Services/Audio/NAudioLoopbackCaptureService.cs`
- Create: `tests/ListenToWrite.Tests/AudioChunkerTests.cs`

- [ ] **Step 1: Write failing chunker tests**

Test that five seconds of PCM data produces one chunk, low-volume samples are marked silent, and chunk sequence numbers increase monotonically.

- [ ] **Step 2: Implement chunking and WAV encoding**

Keep chunking independent from NAudio so tests can feed byte arrays directly. Encode chunks as WAV bytes before provider submission.

- [ ] **Step 3: Implement loopback capture service**

Wrap `WasapiLoopbackCapture`, forward PCM buffers into `AudioChunker`, and expose chunk events.

- [ ] **Step 4: Run verification**

Run: `dotnet test --filter AudioChunkerTests`

Expected: all audio chunking tests pass.

- [ ] **Step 5: Commit**

Run:

```bash
git add src/ListenToWrite.App/Services/Audio tests/ListenToWrite.Tests/AudioChunkerTests.cs
git commit -m "feat: add system audio chunking pipeline"
```

## Task 4: Transcription Providers And Orchestrator

**Files:**
- Create: `src/ListenToWrite.App/Services/Transcription/ITranscriptionProvider.cs`
- Create: `src/ListenToWrite.App/Services/Transcription/TranscriptionRequest.cs`
- Create: `src/ListenToWrite.App/Services/Transcription/TranscriptionResult.cs`
- Create: `src/ListenToWrite.App/Services/Transcription/MockTranscriptionProvider.cs`
- Create: `src/ListenToWrite.App/Services/Transcription/OpenAiCompatibleTranscriptionProvider.cs`
- Create: `src/ListenToWrite.App/Services/Transcription/TranscriptionOrchestrator.cs`
- Create: `tests/ListenToWrite.Tests/TranscriptionOrchestratorTests.cs`

- [ ] **Step 1: Write failing orchestrator tests**

Test that silent chunks are skipped, transcript results are emitted in sequence order, and provider failures produce error events without losing later chunks.

- [ ] **Step 2: Implement provider interface and mock provider**

The mock provider returns deterministic Chinese text based on the chunk sequence number.

- [ ] **Step 3: Implement OpenAI-compatible provider**

Post `multipart/form-data` to `{BaseUrl}/audio/transcriptions` with `file`, `model`, optional `language`, and optional `response_format=json`. Use `Authorization: Bearer {ApiKey}`.

- [ ] **Step 4: Implement orchestrator**

Queue chunks, process one request at a time, retry transient provider failures, and emit UI events for `transcribing`, `transcript`, `warning`, and `error`.

- [ ] **Step 5: Run verification**

Run: `dotnet test --filter TranscriptionOrchestratorTests`

Expected: all orchestration tests pass.

- [ ] **Step 6: Commit**

Run:

```bash
git add src/ListenToWrite.App/Services/Transcription tests/ListenToWrite.Tests/TranscriptionOrchestratorTests.cs
git commit -m "feat: add configurable transcription pipeline"
```

## Task 5: WebView Bridge And Export

**Files:**
- Modify: `src/ListenToWrite.App/MainWindow.xaml.cs`
- Create: `src/ListenToWrite.App/Models/BridgeCommand.cs`
- Create: `src/ListenToWrite.App/Services/Export/TranscriptExportService.cs`
- Create: `tests/ListenToWrite.Tests/TranscriptExportServiceTests.cs`

- [ ] **Step 1: Write failing export tests**

Test that transcript segments export as readable UTF-8 text with timestamps and Chinese content preserved.

- [ ] **Step 2: Implement bridge commands**

Support `startListening`, `stopListening`, `saveSettings`, `loadSettings`, `clearTranscript`, `exportTranscript`, and `testProvider`.

- [ ] **Step 3: Implement event dispatch**

Serialize `UiEvent` instances and send them to the frontend with `CoreWebView2.PostWebMessageAsJson`.

- [ ] **Step 4: Run verification**

Run: `dotnet test --filter TranscriptExportServiceTests`

Expected: export tests pass.

- [ ] **Step 5: Commit**

Run:

```bash
git add src/ListenToWrite.App/MainWindow.xaml.cs src/ListenToWrite.App/Models/BridgeCommand.cs src/ListenToWrite.App/Services/Export tests/ListenToWrite.Tests/TranscriptExportServiceTests.cs
git commit -m "feat: connect desktop bridge and transcript export"
```

## Task 6: Frontend Interface

**Files:**
- Create: `src/ListenToWrite.App/Web/index.html`
- Create: `src/ListenToWrite.App/Web/styles.css`
- Create: `src/ListenToWrite.App/Web/app.js`

- [ ] **Step 1: Build the visual structure**

Create the studio-style layout with hero status, listening controls, provider settings, transcript stream, audio meter, and activity timeline.

- [ ] **Step 2: Wire frontend commands**

Use `window.chrome.webview.postMessage` to call bridge commands and listen for backend events through `window.chrome.webview.addEventListener("message", ...)`.

- [ ] **Step 3: Add graceful browser fallback**

When WebView bridge is unavailable, use mock events so the UI can still be opened from a file during design review.

- [ ] **Step 4: Run verification**

Open `src/ListenToWrite.App/Web/index.html` directly and confirm layout renders. With .NET SDK installed, run `dotnet run --project src/ListenToWrite.App/ListenToWrite.App.csproj`.

- [ ] **Step 5: Commit**

Run:

```bash
git add src/ListenToWrite.App/Web
git commit -m "feat: add studio transcription interface"
```

## Task 7: End-To-End Verification

**Files:**
- Modify: `README.md`
- Modify: `.gitignore`

- [ ] **Step 1: Document setup**

Add README instructions for installing .NET 8 SDK, setting provider values, running tests, and launching the app.

- [ ] **Step 2: Run test suite**

Run: `dotnet test`

Expected: all automated tests pass when .NET 8 SDK is available.

- [ ] **Step 3: Run app manually**

Run: `dotnet run --project src/ListenToWrite.App/ListenToWrite.App.csproj`

Expected: the desktop window opens, mock provider can generate transcript events, and OpenAI-compatible settings can be saved.

- [ ] **Step 4: Commit**

Run:

```bash
git add README.md .gitignore
git commit -m "docs: add setup and verification guide"
```

## Self-Review

- Spec coverage: the plan covers Windows desktop shell, WebView2 UI, loopback audio capture, chunked near-real-time transcription, configurable provider settings, export, privacy notes, and testing.
- Placeholder scan: no incomplete markers or unspecified provider behavior remains.
- Type consistency: shared records are introduced before services use them; bridge command names match frontend command names; provider settings are shared by configuration and provider layers.

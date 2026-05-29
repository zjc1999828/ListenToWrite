const bridge = window.chrome?.webview;

const state = {
  listening: false,
  settings: {
    provider: {
      providerName: "openai-compatible",
      baseUrl: "https://api.openai.com/v1",
      apiKey: "",
      model: "gpt-4o-mini-transcribe",
      language: "zh",
      useMockProvider: true
    },
    chunkSeconds: 5,
    silenceThreshold: 0.015,
    exportDirectory: ""
  },
  segments: []
};

const elements = {
  statusDot: document.querySelector("#statusDot"),
  statusText: document.querySelector("#statusText"),
  providerPill: document.querySelector("#providerPill"),
  meter: document.querySelector(".meter"),
  transcript: document.querySelector("#transcript"),
  timeline: document.querySelector("#timeline"),
  segmentCount: document.querySelector("#segmentCount"),
  startButton: document.querySelector("#startButton"),
  stopButton: document.querySelector("#stopButton"),
  clearButton: document.querySelector("#clearButton"),
  exportButton: document.querySelector("#exportButton"),
  testButton: document.querySelector("#testButton"),
  saveSettingsButton: document.querySelector("#saveSettingsButton"),
  useMock: document.querySelector("#useMock"),
  baseUrl: document.querySelector("#baseUrl"),
  apiKey: document.querySelector("#apiKey"),
  model: document.querySelector("#model"),
  language: document.querySelector("#language")
};

function send(type, payload = null) {
  if (bridge) {
    bridge.postMessage({ type, payload });
    return;
  }

  runMockCommand(type, payload);
}

function readSettingsFromForm() {
  return {
    ...state.settings,
    provider: {
      providerName: "openai-compatible",
      baseUrl: elements.baseUrl.value.trim(),
      apiKey: elements.apiKey.value.trim(),
      model: elements.model.value.trim(),
      language: elements.language.value.trim() || "zh",
      useMockProvider: elements.useMock.checked
    }
  };
}

function applySettings(settings) {
  state.settings = settings;
  elements.useMock.checked = Boolean(settings.provider.useMockProvider);
  elements.baseUrl.value = settings.provider.baseUrl ?? "https://api.openai.com/v1";
  elements.apiKey.value = settings.provider.apiKey ?? "";
  elements.model.value = settings.provider.model ?? "gpt-4o-mini-transcribe";
  elements.language.value = settings.provider.language ?? "zh";
  elements.providerPill.textContent = settings.provider.useMockProvider ? "Mock Provider" : settings.provider.model;
}

function handleEvent(event) {
  const type = event.type;

  if (type === "settings") {
    applySettings(event.payload);
  }

  if (type === "status") {
    state.listening = Boolean(event.payload?.listening);
    elements.statusText.textContent = event.message;
    elements.statusDot.classList.toggle("live", state.listening);
    elements.meter.classList.toggle("live", state.listening);
  }

  if (type === "level") {
    updateMeter(event.payload?.peakLevel ?? event.payload?.chunk?.peakLevel ?? Math.random() * 0.8);
  }

  if (type === "transcribing" || type === "warning" || type === "error" || type === "exported") {
    addTimeline(event.message, type);
  }

  if (type === "transcript") {
    addTranscript(event);
    addTimeline(`收到文本：${event.message.slice(0, 28)}${event.message.length > 28 ? "..." : ""}`, type);
  }

  if (type === "cleared") {
    state.segments = [];
    renderTranscript();
    addTimeline(event.message, type);
  }
}

function updateMeter(level) {
  const normalized = Math.max(0.08, Math.min(1, Number(level) || 0.12));
  document.querySelectorAll(".meter span").forEach((bar, index) => {
    const variance = 0.4 + ((index % 5) * 0.14);
    bar.style.setProperty("--level", String(Math.max(0.1, Math.min(1, normalized * variance + 0.16))));
  });
}

function addTranscript(event) {
  state.segments.push({
    text: event.message,
    timestamp: event.timestamp ? new Date(event.timestamp) : new Date(),
    sequenceNumber: event.payload?.sequenceNumber ?? state.segments.length
  });
  renderTranscript();
}

function renderTranscript() {
  elements.segmentCount.textContent = `${state.segments.length} 段`;
  elements.transcript.classList.toggle("empty", state.segments.length === 0);

  if (state.segments.length === 0) {
    elements.transcript.innerHTML = "<p>点击“开始监听”后，中文转写会出现在这里。你也可以先使用模拟 Provider 体验界面流动感。</p>";
    return;
  }

  elements.transcript.innerHTML = state.segments
    .sort((a, b) => a.sequenceNumber - b.sequenceNumber)
    .map((segment) => `
      <article class="segment">
        <time>${segment.timestamp.toLocaleTimeString("zh-CN", { hour12: false })}</time>
        <p>${escapeHtml(segment.text)}</p>
      </article>
    `)
    .join("");
  elements.transcript.scrollTop = elements.transcript.scrollHeight;
}

function addTimeline(message, type = "status") {
  const item = document.createElement("li");
  item.className = type;
  item.textContent = `${new Date().toLocaleTimeString("zh-CN", { hour12: false })} · ${message}`;
  elements.timeline.prepend(item);

  while (elements.timeline.children.length > 16) {
    elements.timeline.lastElementChild.remove();
  }
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll("\"", "&quot;");
}

function runMockCommand(type, payload) {
  if (type === "loadSettings") {
    handleEvent({ type: "settings", message: "设置已加载。", payload: state.settings });
  }

  if (type === "saveSettings") {
    applySettings(payload);
    handleEvent({ type: "settings", message: "设置已保存。", payload });
    addTimeline("设置已保存。", "status");
  }

  if (type === "startListening") {
    handleEvent({ type: "status", message: "正在监听电脑输出音频。", payload: { listening: true } });
    addTimeline("Mock 模式已启动。", "status");
    window.mockTimer = window.setInterval(() => {
      handleEvent({ type: "level", payload: { peakLevel: 0.35 + Math.random() * 0.5 } });
      handleEvent({
        type: "transcript",
        message: `模拟中文转写：这是第 ${state.segments.length + 1} 个准实时音频片段。`,
        timestamp: new Date().toISOString(),
        payload: { sequenceNumber: state.segments.length }
      });
    }, 3200);
  }

  if (type === "stopListening") {
    window.clearInterval(window.mockTimer);
    handleEvent({ type: "status", message: "已暂停监听。", payload: { listening: false } });
  }

  if (type === "clearTranscript") {
    handleEvent({ type: "cleared", message: "转写内容已清空。" });
  }

  if (type === "exportTranscript") {
    handleEvent({ type: "exported", message: "浏览器预览模式不会写入本地文件。" });
  }

  if (type === "testProvider") {
    handleEvent({ type: "status", message: "Provider 测试成功：模拟连接正常。", payload: { listening: false } });
    addTimeline("Provider 测试成功。", "status");
  }
}

elements.startButton.addEventListener("click", () => send("startListening"));
elements.stopButton.addEventListener("click", () => send("stopListening"));
elements.clearButton.addEventListener("click", () => send("clearTranscript"));
elements.exportButton.addEventListener("click", () => send("exportTranscript"));
elements.testButton.addEventListener("click", () => send("testProvider"));
elements.saveSettingsButton.addEventListener("click", () => send("saveSettings", readSettingsFromForm()));

bridge?.addEventListener("message", (message) => handleEvent(message.data));

send("loadSettings");
updateMeter(0.18);

// Loaded at document creation only for the local Muse web bundle.
(() => {
  if (location.origin !== "https://muse-preview.invalid" || window !== top) return;
  const surface = "full-app";
  window.__hatchWindowsHost = true;
  window.__hatchWindowsApp = true;
  window.__endoShouldSendClientTelemetry = false;
  window.__endoBoot = {
    surface, generation: 1, locale: "en_US", windowTitle: "Muse preview",
    nativeDictation: false, nativeVoiceCall: false, webVoiceCallsDisabled: true
  };

  const actions = new Set();
  const errors = [];
  const startup = window.__previewTiming === true ? {} : null;
  function mark(name) {
    if (startup && !(name in startup)) startup[name] = Math.round(performance.now());
  }
  if (startup) {
    const observer = new MutationObserver(() => {
      if (document.querySelector('[data-testid="embed-boot-rail"]')) mark("loadingMs");
      if (document.querySelector('[data-testid="hatch-nav-chat"]')) {
        mark("chatRailMs");
        observer.disconnect();
      }
    });
    observer.observe(document, { childList: true, subtree: true });
    window.previewTiming = () => ({
      ...startup,
      sampledMs: Math.round(performance.now()),
      controls: document.querySelectorAll('button, [role="button"], input, textarea').length,
      railVisible: !!document.querySelector('[data-testid="hatch-nav-chat"]')?.getClientRects().length,
      loading: !!document.querySelector('[data-testid="embed-boot-rail"]'),
      errorCount: errors.length
    });
  }
  let initialized = false;
  const error = e => {
    if (errors.length < 5) errors.push(String(e?.message ?? e).slice(0, 220));
  };
  addEventListener("error", e => error(e.message));
  addEventListener("unhandledrejection", e => error(e.reason));

  function start() {
    if (initialized) return;
    try {
      // No account, session, service credentials, remote VM or local capabilities.
      window.endoHatch.init({
        surface, platform: "windows", displayName: "WebView2 preview",
        hostCapabilities: {
          deviceNoun: "pc", settingsApp: "windowsSettings", replaceVm: false,
          fileAccess: { grant: "inApp", appPermissions: false, blockedFoldersNeedAccess: false }
        },
        nativeSettingsWindow: false, automaticVmWakeAllowed: false,
        localConnectors: [], vms: [], vmName: "", gatewayUrl: "",
        timeSpentEligible: false, viewerLocale: "en_US"
      });
      window.endoHatch.setComposerInset(0);
      initialized = true;
      mark("initializedMs");
    } catch (e) { error(e); }
  }
  // Keep action names and, in timing mode, only an allowlisted connection state.
  window.webkit = { messageHandlers: { endoHatch: {
    postMessage(message) {
      const action = message?.action;
      if (typeof action !== "string") return;
      if (actions.size < 80) actions.add(action);
      if (action === "ready") {
        mark("readyMs");
        queueMicrotask(start);
      }
      if (startup && action === "connectionState") {
        mark("firstStateMs");
        startup.state = ["connected", "disconnected", "connecting", "error"].includes(message.state)
          ? message.state : "unknown";
      }
      if (action === "embedFatal" || action === "embedRootFailed") error(action);
    }
  } } };
  window.previewReport = () => ({
    initialized,
    desktop: document.documentElement.hasAttribute("data-hatch-windows-app"),
    // Count callable members, never inspect account state or callback payloads.
    methods: Object.keys(window.endoHatch ?? {}).filter(
      name => typeof window.endoHatch[name] === "function"
    ).sort(),
    modules: Object.keys(window.__endoChunkNames ?? {}).length,
    elements: document.querySelectorAll("#root *").length,
    controls: document.querySelectorAll('button, [role="button"], input, textarea').length,
    loading: !!document.querySelector('[data-testid="embed-boot-rail"]'),
    actions: Array.from(actions), errors,
    views: Array.from(document.querySelectorAll("[data-testid]"), el => el.dataset.testid).slice(0, 45)
  });
})();

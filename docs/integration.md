# Muse on Windows · account integration and native behaviour

The [Windows companion](../README.md) loads the official Muse website in a dedicated WebView2 profile. On one test account, existing chats appeared and the session survived relaunch. The [offline preview](../README.md#offline-compatibility-lab) is a separate experiment with the 16.1 interface. It has no live account connection.

Paths under `build/` refer to files generated locally. The [reproduction steps](#reproduce-the-analysis) cover the checked-in tools. The comparison snapshots below describe a historical experiment.

[Interface inventory](desktop-interface.md) · [Native catalogue](native-types.csv) · [Feature checklist](parity.md)

## Where authentication belongs

| Question | Evidence | Consequence |
|---|---|---|
| Can Windows host the account experience? | Meta [documents web sign-in](https://www.meta.com/help/superintelligence/1331373868832401/). A fresh private WebView2 received HTTP 200 and displayed the real sign-in form. The user completed the separate normal-profile test. | Ship the hosted site for personal chat. The site handles sign-in, account checks, history and session renewal. Windows opens the page and keeps a dedicated browser profile. |
| Does signing in establish a working Mac client session? | The native image distinguishes browser login, handoff and recovery, plus account eligibility, activation and separate service connection states. The extracted page can report ready with an empty timeline and no service. | Treat page readiness, identity, account access and agent connectivity as four distinct conditions. No supported third-party way to hand off the web session to this desktop bundle was found. |
| Can we use a developer API key for the same agent? | The [Meta Model API](https://dev.meta.ai/docs/overview) exposes model inference. Its documentation reviewed here did not provide personal Muse thread access. | A model call would create a separate assistant experience. Maintain account continuity via the official site. |
| Can we add our own tools? | The [Muse platform](https://platform.muse.ai/docs) and [custom connectors](https://www.meta.com/en-gb/help/superintelligence/1687253048996149/) let Muse use services. [Poppy](https://muse.ai/blog/poppy-personal-agent-protocol) describes interaction with businesses. | These interfaces run in the opposite direction from a replacement chat client. Investigate a narrow, user-authorised connector for a specific service. No direct Windows device bridge was established. |

## Native evidence and remaining uncertainty

The [Swift reader](../tools/analyse_muse.py) walks Mach-O sections and Swift nominal type and field descriptors in the Intel slice. It identified 518 classes, 1,265 structures and 907 enumerations under Endo. The catalogue includes nested names and field or case counts. It cannot recover original Swift source. Extensions, stripped metadata, other modules, indirect descriptors and implementation details can be absent. The Windows tests did not run macOS code.

| Evidence in Muse 16.1 | Likely responsibility | Windows treatment |
|---|---|---|
| `LoginWindowView`, `NativeSavedAccountCoordinator`, `MacPasskeyAuthorizer`, `AuthLoginPhase` | Account selection, native authentication and a web login option. | Keep the provider's actual login UI. No Windows credential form. |
| `AuthBrowserPurpose`, `AuthBrowserPresentation`, `AuthHostedLoginEffect` | A browser may be preloaded, displayed, retried or asked to complete handoff. | A single visible WebView2 with user-initiated login popups. Live popup, passkey and recovery paths remain unverified. |
| `HatchWebAccountReason`, `HatchAccountDestination`, `HatchWebAccountOutcome` | Account access can require more setup, an eligibility decision or a checkpoint after sign-in. | Let the hosted page display the next step. An HTTP success or a loaded window does not prove account access. |
| `HatchWebSessionRecovery.Outcome`, `AuthSessionRefresh`, `HatchConnectionStatus` | Restoring an account and connecting to the agent can succeed or fail separately. | Keep a stable profile. Let the site recover or prompt. Verify expiry and logout independently from restarting the window. |
| `HatchEmbeddedWebViewManager`, `HatchEmbedSurface`, `ChatPanel`, `QuickChatViewModel` | Main application and thread presentations share a web surface with host assistance. | Reuse the existing window for a future summon shortcut to avoid parallel conversations. |
| `EndoDictationSnapshot.Phase`, `VoiceCallBotState`, `VoiceCallSessionPolicy.JoinState` | Dictation, voice activity and call setup have different lifecycles. | The connected window now prompts for user-initiated microphone access. Native system-wide dictation is separate. |
| `FirstRunCapability`, `SystemPermissionState`, `HatchEmbedActionPolicy` | Permission screens reflect actual native capabilities. | Enable individual features only when a Windows adapter exists. No remote page to native command forwarding. |

These are interpretations of type names, enum cases, UI labels and web behaviour. A list of cases is not an observed execution trace. The exact Mac sign-in sequence, server decisions and recovery timings remain unverified.

## Where desktop startup waits

**What the Mac build establishes.** The main desktop entry creates a pending initial-data promise and passes it into its React component tree. It publishes a JS interface and announces readiness to the host. The host initialisation handler resolves that pending data. The full-window route also has a separate loading view. The web UI distinguishes presentation, account status and service connection. In this entry path I found no standalone login screen taking over when the native initialisation is absent.

**Controlled test on Windows.** Each row is an offline WebView2 observation from the unmodified 16.1 HTML, after a five-second wait. Every configuration registered 988 module names and exposed the initialisation function. No interactive profile, account or live service was used.

| Host setup | Visible result | Controls | Connection signal |
|---|---|---:|---|
| Page alone (`build/comparison-standalone.json`) | Blank view | 0 | No receiver installed |
| Windows layout only (`build/comparison-desktop.json`) | Loading skeleton | 0 | No receiver installed |
| Listener installed, preview initialisation held (`build/comparison-waiting.json`) | Page signalled ready, skeleton remained | 0 | None yet |
| Same document, preview initialisation released (`build/comparison-initialized.json`) | Chat rail and composer | 13 | Disconnected |

To repeat the last two observations, run the offline host with the existing preview startup callback deferred at the ready event. Sample visible controls, the loading indicator, and only the connection status enum. Release that same callback once, without reloading the page, and sample again. The test recorded no JS errors in either phase. This tests rendering and the host handshake only. The lack of a login screen offline cannot rule out a route requiring live service data.

**Native corroboration.** The Intel Swift metadata links the login view to the app delegate and authentication manager. The manager tracks browser presentation, admission and activation. The app delegate tracks account admission separately from first-run setup. The embedded web view manager has separate fields for page readiness and whether a web connection has been made. These are type relationships, not a recorded Mac runtime trace.

**Thirty-second comparison.** After building the offline preview, run `Start-Process .\build\MusePreview.exe -ArgumentList '--timing' -WindowStyle Hidden -Wait`. The timing report (`build/startup-timing.json`) uses the local page's navigation clock. In one trial, ready arrived at 1.20 seconds, the connection reported disconnected at 1.30 seconds and the chat rail mounted at 1.31 seconds. At 2, 5, 15 and 30 seconds the rail was visible, with no recorded JS errors, and the last reported state remained disconnected. The offline profile contains no personal history. These measurements cannot establish Mac cache behaviour or reconnection.

**Mac comparison.** Keep the current account signed in. Record the app version and approximate time from opening the app to reading an existing conversation. Quit fully, relaunch offline for 30 seconds, then reconnect without restarting. Distinguish visible controls from readable history. Record any prompts and whether recovery required a click. Timings from the app icon include native launch overhead. Compare the sequence of screens first. No personal content is required.

## Compatibility tests

**Offline startup** — Windows sets the desktop layout markers and installs an action-name listener before navigation. The shipped app creates its import map, publishes desktop callbacks and signals readiness. The test host supplies presentation settings, no service connection and an empty set of local connectors. Chat and Settings render. Library stalled in the disconnected trial.

**Original UI, real round trip** — The Windows button calls `setTheme` on the local page. The probe checks that the document switches mode and the page emits `themeChanged`. In this build `settingsThemeChanged` was also observed. Compare Settings before (`build/settings.png`) and after (`build/theme.png`). No bundled files were patched. Reuse this test pattern for a single shortcut or window preference before implementing privileged operations.

**Windows draft handoff.** The offline 16.1 preview now accepts text through `restoreComposerText(text, {isDictationUsed:false})`. The isolated `--composer-test` opens Quick draft (`build/composer-pad.png`), enters a multiline sample with quoted text, presses Insert into preview, and checks the return value and visible composer (`build/composer-test.png`). The application passes text as a JavaScript string literal encoded by the framework. No message is sent. This establishes that a Windows control can populate the extracted composer offline. Session admission, service connectivity and message delivery remain unverified. The connected website uses a manual paste instead and receives no injected script.

**Coverage** — The [JS parser](../tools/bridge.cjs) finds the desktop export object and follows the dispatcher's named imports. It cross-checks the 126 top-level functions with all three offline snapshots. Five were invoked across the startup, settings, theme and composer tests. There were 189 distinct static message names and 14 observed names. Four call sites had unresolved action names. Dynamic calls, aliasing, local variable shadowing and channels outside the main dispatcher can change the totals. Native direct matches are string evidence only. Every match is a candidate for a Windows contract test.

## Profile separation and limits

- [Connected.cs](../host/Connected.cs) uses `%LOCALAPPDATA%\MuseWindowsCompanion\Web`. It allows HTTPS navigation to the configured account domains, displays the origin, restricts downloads and blocks custom schemes. Native host objects, web messages and password autosave are disabled. It injects no scripts and reads no page contents in the interactive window. Normal web input goes to the site. Use Muse's own logout on a shared computer. Closing the app preserves the profile.
- The connected smoke test uses a separate InPrivate profile and checks public page loading without capturing the page. No diagnostic capture runs in the interactive mode. The synthetic [storage test](../tools/ProfileCheck.cs) verifies a random value across two offline processes at a separate local test origin. Only the user's manual check establishes signed-in persistence.
- [Preview.cs](../host/Preview.cs) runs the extracted page with its own origin and separate folders under `%LOCALAPPDATA%\MuseWebPreview`. Its WebView2 scripts and diagnostics are confined to the local UI. The [Microsoft profile guide](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/user-data-folder) and [host security guidance](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security) inform this separation.
- `More → Open in browser` launches the fixed Muse homepage in the user's default browser. It does not transfer the companion session. Use it when a provider requires a full browser. See [Windows controls](../README.md#windows-controls) for the desktop integrations. Live notification delivery, voice, file transfers, provider-specific popups and native automation are outside the verified text experience. No live messages were sent during testing.

## Reproduce the analysis

Use the [Windows build prerequisites](../README.md#build-from-source) plus Node.js and npm. Build the two apps once. Then run these commands in PowerShell from the repository root. Close the preview before rebuilding it.

```powershell
npm ci --prefix tools --ignore-scripts --no-audit --no-fund
python -B tools/build_preview.py --shell-test
function Invoke-MuseCheck([string]$File, [string[]]$Options) {
    $result = Start-Process -FilePath $File -ArgumentList $Options -WindowStyle Hidden -Wait -PassThru
    if ($result.ExitCode -ne 0) { throw "$File failed with exit code $($result.ExitCode)" }
}
Invoke-MuseCheck .\build\MusePreview.exe '--smoke'
Invoke-MuseCheck .\build\AmusedConnected.exe '--check-policy'
Invoke-MuseCheck .\build\AmusedConnected.exe '--smoke'
$run = [guid]::NewGuid().ToString('N')
Invoke-MuseCheck .\build\ProfileCheck.exe @('write', $run)
Invoke-MuseCheck .\build\ProfileCheck.exe @('read', $run)
python tools/analyse_muse.py
python tools/check_muse.py
```

Only the connected smoke test loads the public Muse site. npm needs the registry on a cold install. The analysis writes the Markdown inventory and CSV catalogue from scratch. For a new DMG, review the hash, structures and expected counts before carrying any result forward.

# Design notes and Mac comparison guide

These notes preserve the initial feasibility study. The Windows companion uses WinForms and WebView2. The WPF and independent assistant designs below are alternatives that were explored. See the [README](../README.md) for current features and builds.

## Feasibility and build plan

The [shipping design](../README.md#how-it-works) follows option A to preserve existing accounts. Keep the local desktop bundle separate while assessing which capabilities can be implemented using supported interfaces.

Start with the [53-feature parity checklist](parity.md). It links each feature to the supplied build and gives a Windows acceptance test. The [read-only checker](../tools/check_muse.py) verifies those references.

## Architecture options

| Approach | What the user gets | Main constraint |
|---|---|---|
| **A. Companion to the existing Muse account** | The official Muse site with tray controls, a configurable shortcut and a compact window. | User-tested sign-in and history. A handoff to local PC tools remains unverified. |
| **B. Independent Windows assistant** | Full control over Quick Chat, the conversation model, voice, files, approvals and desktop tools. Can use Meta's models through a documented provider. | We own data, model costs, memory, tools and scheduling. Start with a separate history. There is no verified account migration or live Muse sync. |
| **C. Authorised Muse client integration** | Potentially the closest match, including personal account and desktop capabilities. | Depends on Meta providing a suitable client interface and authorisation. No such contract was identified in the materials reviewed. |

Meta describes [personal Muse sign-in and side chats](https://www.meta.com/help/superintelligence/1331373868832401/), [connectors including custom ones](https://www.meta.com/en-gb/help/superintelligence/1687253048996149/) and [browser handoff](https://www.meta.com/help/superintelligence/2124746764949121/). A connector lets Muse use a service. That does not establish a way to build a replacement Muse client. [Meta Model API](https://dev.meta.ai/docs/overview) documents inference and transcription. I found no documented API there for fetching a person's Muse chats, memory, delegated tasks or linked accounts.

## What the DMG establishes

| Observed in the supplied image | Engineering interpretation |
|---|---|
| Muse 16.1, build 1137910674, bundle `com.meta.endo`, minimum macOS 15.0. Universal x86-64 and arm64 Mach-O, 180,486,688 bytes. | The Mac executable contains substantial native implementation. No Windows executable was identified. |
| AppKit, SwiftUI, WebKit, native window and composer classes, WebKit messaging, and a 45,815,385-byte `Resources/hatch/index.html` with React runtime markers. | Strong evidence for a hybrid desktop client. Host capability checks for composer and connection ownership suggest the split can vary by surface. |
| 54 web locale files, 46 native localised string tables, 10,193 British English web keys and 85 client configuration entries. | The web layer covers many platforms and variants. Counting labels as shipped Mac features would overstate scope. |
| Window and panel controllers, local file viewers, dictation, live voice, browser runtime management, local sync and computer-use components. | A web companion alone cannot guarantee integration with Windows applications. [Meta's Mac guide](https://www.meta.com/help/superintelligence/1126304576638594/) corroborates files, local apps, permission levels and confirmations. |
| Stream processing, connection recovery, remote agent status, VM provisioning and file clients. | A client alone cannot reproduce the hosted agent. No standalone assistant model or complete server implementation was identified in the image. |
| Windows-specific layout, font, login, permission and startup branches alongside a Windows promotion string. | Meta has considered Windows in shared code. This is no proof of release, timeline or Windows technology stack. The [official download page](https://ai.meta.com/muse/download/) reviewed on 12 December 2026 lists Mac and mobile. |

The executable includes internal and experimental paths. A striking example is shared agents, where the same resources offer creation and describe retirement. The [Windows evidence table](parity.md#windows-specific-clues-in-the-mac-package) separates actual layout branches from translation-only evidence.

## Earlier design proposal for an independent assistant

Target Windows 11 first. Use **C# and WPF** for the native shell, with [WebView2](https://learn.microsoft.com/en-us/microsoft-edge/webview2/get-started/wpf) for web surfaces. This keeps tray, activation, focus, audio and permission prompts in Windows code. For B, an original bundled TypeScript/React UI can reuse the conversation view across two windows. Avoid maintaining independent copies of state in each window.

| Layer | Responsibility and design |
|---|---|
| Shell | One process owns window placement, tray, launch settings, [global shortcuts](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey) and [app notifications](https://learn.microsoft.com/en-us/windows/apps/develop/notifications/app-notifications/). Try Ctrl+Alt+Space for Quick Chat if available. Handle conflicts. Hold-to-talk needs separate key-up handling. |
| Presentation | Full view contains collapsible navigation, main timeline, composer and optional resizable work pane. Quick Chat is a small focused window with a draft, attachments, voice entry and expand action. Settings, call overlay and approvals are distinct surfaces. These are proposed layouts pending Mac measurements. |
| Boundary | Keep the remote Muse site, our local UI and generated previews in separate trust contexts. No native tool bridge for remote pages or preview content. Only the packaged UI may send narrowly typed requests. Validate source, payload and current permission in native code. Follow [Microsoft's WebView2 guidance](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security). |
| State for B | One conversation service owns threads, drafts, message events and work status. Use local SQLite scoped to the user and service identity. Store secrets separately in the OS credential store. Relate a request, its approvals and result by stable IDs. Resume partial work without replaying a completed action. |
| Agent for B | Begin with a deterministic test provider, then add streaming replies and transcription through an authorised model API. The model proposes actions. A local policy check and user approval decide whether an adapter can execute them. |
| Local tools for B | Start with user-selected files. Separate local preview, model disclosure and writes. Next evaluate [Microsoft Graph](https://learn.microsoft.com/en-us/graph/overview) for connected Microsoft 365 data. Use [window capture](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture) and [UI Automation](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-overview) only in a later, visible, revocable session. |
| Background work | A local scheduler can run while the PC is available. Define what happens after sleep, missed triggers and restart. Work that must continue when the PC is off needs an authorised hosted service. Local actions wait for the device and valid consent. |

### First end-to-end demo for an independent assistant

Press the shortcut in a text editor, drop a sample text file onto Quick Chat and ask for a summary. Review what will leave the device. Stream the response, expand into the full window and ask a follow-up before the first response finishes. Request a new file containing the summary. Show the path and preview, deny once, then approve a fresh request. Reopen the app and check the draft, thread, file and approval history.

Test against a temporary folder and a simulated provider first. Repeat with a lost network connection, file renamed after approval, revoked access, duplicate completion event and locked desktop. Each run must end with either the one approved write or no write. This checks the riskiest boundaries before adding broad automation.

### Order of work

| Scope | Delivery |
|---|---|
| 1 · 19 items | Desktop and text-chat baseline. Implement the demo first, then fill in identity, accessibility, notifications, search and recovery. For A, record which behaviours the web product already supplies. |
| 2 · 19 items | Voice and dictation, local productivity, richer documents, spaces, scheduling and connected services. |
| 3 · 7 items | Source-specific sync, camera and location, supervised browser and application control. Start with read-only access and test revocation. |
| Hold · 8 items | Account-specific entitlements, hosted sharing, unsupported messaging, locked use, program execution, VM features, payments and ambiguous shared-agent lifecycle. |

## How to confirm parity on a Mac

Use the same account, region, language, build and display scale for both runs where possible. Record which features appear before granting permissions. Use synthetic test data. No Mac app was run during this assessment.

| Walkthrough | Capture for comparison |
|---|---|
| Fresh install → sign in → decline optional prompts → relaunch | Exact screen order, available login methods, required permissions, defaults and recovery links. |
| Main window → Quick Chat → full window → dismiss | Default binding, window bounds, focus, Escape behaviour, panel placement on a second monitor and whether unsent text follows the user. |
| Side chat → attachment → follow-up during work → interrupted connection | Chat context, ordering, editing, stop, upload limits, retry behaviour and notification destination. |
| Dictate into chat and into a second app → start a voice call | Tap versus hold timing, partial text, auto-send default, focus changes, audio cues, interruption, captions and compact call layout. |
| Pick a folder → deny a change → approve a rename → revoke access | Prompt text, grant persistence, blocked paths, undo and task history. |
| Browser task → take over → hand back → stop | Control ownership, preview, blocked sites and visible stop affordance. Compare [Meta's browser guide](https://www.meta.com/help/superintelligence/2124746764949121/). |

For each test record the checklist ID, Mac result, Windows result, evidence capture and discrepancy. Compare layout, motion and accessibility on real devices before claiming visual fidelity.

## Reproduce the static check

Run from the repository root with Python 3.11+ and 7-Zip with HFS+ support on PATH.

```powershell
python tools/check_muse.py
```

The reference SHA-256 is `f0690b365170f09578912dd73fe9e3c3c3db34dbda7daa5453f40759322aa7f6`. The checker lists the image and reads selected entries into memory. It checks identifiers in the [matrix](parity.md) without executing Mac code, exporting bundled UI or printing secrets. Pass a different DMG path as an argument to look for missing markers in another build with the same archive layout. A matching string cannot establish reachability, server behaviour or a default setting.

The assessment used the supplied image, native framework and Swift metadata, packaged resources and public documentation. No private services were queried. The proposed app would use original UI, code, sounds, branding and authorised integrations.

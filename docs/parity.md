# Muse 16.1 desktop parity checklist

Use the IDs to track work. Each row pairs evidence from the supplied Mac build with a **proposed Windows acceptance test**. No row has passed a live Mac comparison yet. The suggested scope assumes an independent app unless it says to open or defer to Muse. See the [design notes](design-notes.md) for the existing-account path.

**When to build** · **1** first working version · **2** expand the assistant · **3** separately permissioned integration · **Hold** requires product, provider or security review. These are recommendations.

**Evidence** · `N` means a native executable marker, including class names, preferences or UI descriptions. `P` means a top-level Info.plist key. `R` means a bundled path under Contents. `H` means an HTML, JS or CSS marker in hatch/index.html. `W` is a British English web translation ID. `C` is a configurable parameter name. A native class plus a UI control gives stronger evidence than a label alone. Configuration names reveal variation, never the live value. The [checker](../tools/check_muse.py) verifies marker presence.

## Desktop shell

| ID | Phase | Mac evidence and behaviour | Windows acceptance test |
|---|---|---|---|
| D01 | 1 | First-run deck, availability gate and system permissions. `N:FirstRunDeckModel` `N:MuseProductionAvailabilityGate` `N:SystemPermissionMonitor` | A fresh install offers setup, explains the chosen service and permits text chat with every optional OS permission declined. |
| D02 | 1 | Main window, resizable panels, sidebar and search. `N:HatchFullWindowDelegate` `H:hatch-full-sidebar` `H:hatch-panel-resize-divider-line` `H:hatch-nav-search` | Resize, move to another monitor and relaunch. The active conversation stays reachable and the window opens on screen. |
| D03 | 1 | A separate Quick Chat panel has its own presentation state. `N:QuickChatViewModel` `N:ChatPanel` `N:quickChatMinSize` | Summon from another app, type, expand to full view and return. Preserve the draft and conversation, then restore focus on dismissal. |
| D04 | 1 | Menu bar controls for opening chat, dictation, calls, updates and quit. `N:MenuBarViewModel` `N:menuBarOnlyMode` `N:Menu bar item that opens the quick chat panel` | Provide a tray menu. Closing the window respects the user's background setting. Explicit Quit stops capture and unregisters shortcuts. |
| D05 | 2 | Optional floating launcher and file drop surface. `N:Show floating button` `N:AmbientDragOverlay` | Hide and restore the launcher from settings. Dropping a file opens a draft for review without sending it. Verify the exact Mac drop targets separately. |
| D06 | 1 | Configurable summon, push-to-talk and dictation bindings. Mac choices include double Option and Option+Space. `N:CustomShortcutStore` `N:doubleTapOption` `N:optionSpace` `N:_pushToTalkKey` | Record, disable and restore a shortcut. A conflict explains how to choose another binding. Holding a key cannot open duplicate panels. |
| D07 | 1 | Run at login and optional presence in the menu bar. `N:LaunchAtLoginManager` `N:_showMenuBarItem` `H:Run on startup` | Opt in, sign out and back in. One process starts. A managed or disabled startup option reports the effective state. |
| D08 | 2 | Keep-awake modes while working, always or off. `N:keepAwakeAssertion` `H:Keep computer awake` `H:While working` | In work-only mode release the request after completion, error or cancellation. Never suppress an explicit lock or sleep. |
| D09 | 1 | Reply and task notifications, badges and in-app notices. `N:HatchNativeToastCenter` `H:Allow notifications` `H:hatch-side-chat-unread-indicator` | Click a completion alert to open its thread once. When notifications are disabled, the unread indication still works. |
| D10 | 1 | Appearance, zoom, grouped chat bubbles and reduced motion. `N:AppearanceSettings` `N:_webZoom` `W:37nbZL` `W:1XEPqu` `W:3Gt8wH` `H:hatch-chat-groupable-bubble` | Light, dark and system choices persist. Check keyboard navigation, high contrast, reduced motion and 200% text scaling in both windows. |
| D11 | 2 | URL handlers and externally shared links. `P:CFBundleURLTypes` `H:hatch-muse-shared-link` | Use an app-owned scheme or verified links. A second activation routes to the existing window. An unknown link never triggers an action. |
| D12 | 2 | Updates, required-version handling and release notes. `N:UpdaterManager` `N:RequiredUpdateUserDriver` `N:HatchReleaseNotesPresenter` `P:SUFeedURL` | Check the app's own signed update channel. Preserve drafts across restart and report a failed update without losing the working build. |

## Conversation and work

| ID | Phase | Mac evidence and behaviour | Windows acceptance test |
|---|---|---|---|
| A01 | 1 | Saved sign-in, passkeys, recovery and logout. `N:NativeSavedAccountStore` `N:MacPasskeyAuthorizer` `N:HatchWebSessionRecovery` `W:186zzS` | Use the chosen provider's supported sign-in. An expired session prompts once. Switching identity cannot expose previous threads or grants. |
| A02 | 1 | Main chat and side chats, pinned reordering, unread state and deletion. `W:11B3wD` `W:3sDm0P` `W:3ys5IW` `W:3g8NTJ` `H:hatch-pinned-side-chat-end-drop-target` | Create two side chats. Pin, reorder, reopen and delete one. The main chat remains intact. Make cross-chat memory explicit. |
| A03 | 1 | Search, recents and quick navigation. `H:hatch-chat-search-toolbar` `H:hatch-quick-search-frame` `W:4rMTX2` | A keyboard search opens the correct result. Clearing search restores the previous position. Deleted data disappears from search. |
| A04 | 1 | Streaming, local conversation cache, typing state, stop and connection recovery. `N:HatchStreamProcessor` `N:ConversationCache` `H:hatch-chat-typing-indicator` `H:hatch-composer-stop-button` `N:HatchConnectionRecoveryGate` | Send a follow-up while work is in progress. Disconnect mid-reply and reconnect. No duplicated message or tool action. Stop leaves a clearly interrupted reply. |
| A05 | 1 | Drafts, replies, editing, deletion and code blocks. `N:ComposerDraftState` `W:3wuGiU` `W:2sQUtU` `W:14X6vR` `H:hatch-code-block-copy` | Keep a separate draft per thread. Quote a message, copy code, fail an edit and recover the text. Confirm deletion. |
| A06 | 1 | Picker, drag and drop, paste, upload progress and removal. `N:FileDragOverlay` `W:2Kq4K7` `W:9gZUq` `W:4Dz0yA` `W:R1GVp` | Add and remove a file before sending. Empty or unsupported files give a clear error. Retrying one upload preserves the draft and other attachments. |
| A07 | 1 | Inline approval cards, previews, queue and history. `H:hatch-inline-approval-card` `H:hatch-approval-request-preview` `W:3XPxyT` `W:1Ehuiz` | Queue two actions. Show target, proposed change and data leaving the PC. Approve one and deny the other. Log outcomes without sensitive payloads. |
| A08 | 1 | One-time, per-task, scheduled and persistent grants with revocation. `W:1xHLDS` `W:33yLrj` `W:30iX2j` `W:3ZDoOJ` `W:47FHFL` | Start with once or deny. A changed target invalidates approval. Later add narrow saved grants with expiry and immediate revocation. |
| A09 | 2 | Scheduled tasks have upcoming runs, pause, run now, edit via chat and run history. `W:49Ks2W` `W:3Vkgl1` `W:2iCJjD` `W:3FghGm` `W:2jRimG` `W:4kNLCN` | Schedule a weekly reminder, pause it and run it manually. Display local time, next run, last outcome and missed-run policy. Test a daylight-saving change. |
| A10 | 2 | Goal hierarchy and proactive ideas in a feed. `W:2pk9VQ` `W:nEENK` `W:3mVDd4` `H:hatch-goal-idea-suggestion-dismiss` `C:hatch_web:hatch_feed_infinite_scroll_enabled_gk` | Add a sub-goal, dismiss a suggestion and disable proactive updates. No suggestion authorises an action. |
| A11 | 2 | Agent identity, instructions, memory and skills. `W:2IaldB` `W:5lVTg` `W:1E21ss` `W:2R4WcR` | Edit the agent's name and a remembered preference, inspect applied instructions and erase the preference. Confirm the next request omits it. |
| A12 | Hold | Service limits, plan choices and usage-dependent calls. `W:3jCMAI` `W:3LI1aL` `W:3NG3QW` | Use real provider limits. A quota failure keeps the draft and explains recovery. Never display invented account usage. |

## Voice, inputs and presence

| ID | Phase | Mac evidence and behaviour | Windows acceptance test |
|---|---|---|---|
| V01 | 2 | Composer dictation, input selection, live level and sound cues. `N:ComposerDictation` `N:AudioInputDeviceWatcher` `N:DictationLevelMeter` `R:Resources/HatchMicOn.m4a` | Select a mic, see a live level and edit the resulting text. Default to review before send. Handle permission denial and device removal. |
| V02 | 2 | System-wide hold or toggle dictation, incremental insertion, auto-send option. `N:DictationTextInsertion` `N:IncrementalDictationInserter` `N:_dictationToggleKey` `N:_dictationAutoSendEnabled` | Dictate into a test editor. Changing focus, encountering a password field or cancelling stops insertion. Offer the transcript for manual recovery. |
| V03 | 2 | Push-to-talk and live calls have separate controls and connection states. `N:VoiceCallManager` `N:VoiceCallReconnectRecoveryCheck` `W:2a3TdV` `W:sPkZ6` `H:Push to talk` | Distinguish talking to the agent from typing by voice. Mute, interrupt, reconnect and end a call. Verify the microphone is released. |
| V04 | 2 | Live captions, compact call window, avatar variations and state animations. `N:VoiceCallCaptionPanelController` `N:VoiceCallPictureInPictureResizeBandView` `W:4qqURW` `R:Resources/HatchWorking.mp4` | Continue a call with the main window hidden, resize captions and switch to a static indicator. Use independent art and sounds. |
| V05 | 3 | Photo capture, media sync and optional location for chat or calls. `P:NSCameraUsageDescription` `P:NSPhotoLibraryUsageDescription` `P:NSLocationWhenInUseUsageDescription` `N:CameraCapture` `N:MediaLibrarySync` | Ask separately for each input. Preview a photo or approximate location before sharing. Denial leaves ordinary chat usable. |

## Files, workspaces and connectors

| ID | Phase | Mac evidence and behaviour | Windows acceptance test |
|---|---|---|---|
| F01 | 1 | Local files, folder exclusions and separate write permission. `P:NSDocumentsFolderUsageDescription` `P:NSRemovableVolumesUsageDescription` `N:Blocked folders` `H:Write and delete permissions` | Choose one folder. List and preview allowed files locally. Reject excluded children and junctions pointing outside the grant. Ask before sharing file contents. |
| F02 | 2 | File organisation, save and recoverable deletion. `N:SaveFile.swift` `N:files.list.recursive` `H:hatch-file-editor-delete` and [Meta's Mac guide](https://www.meta.com/help/superintelligence/1126304576638594/) | Preview a rename or move with before and after paths. A collision prompts again. Send deletions to the Recycle Bin or fail visibly if unavailable. |
| F03 | 1 | File cards, thumbnails, image, PDF, video, HTML and text preview. `N:FileViewerState` `N:FilePDFView` `N:VideoThumbnailProvider` `N:HTMLThumbnailProvider` `H:hatch-pdf-password-prompt` | Start with text and images. A large, encrypted or unsupported document has a safe fallback. Untrusted previews cannot call desktop tools. |
| F04 | 2 | Library groups recent items, media, files and artefacts. `H:hatch-library-media-grid` `H:hatch-library-allfiles-panel` `H:hatch-library-artifacts-panel` `H:hatch-library-search-results` | Search and reopen an output from another thread. Clearly distinguish a local file, an uploaded copy and a generated item. |
| F05 | 2 | Markdown editor, code and preview surfaces, history, PDF and Markdown export, slides. `R:Resources/markdown-editor.html` `H:hatch-file-editor-history` `W:qi2tL` `W:2CONH1` `H:hatch-slide-editor-toolbar` | Edit and save a document alongside chat, restore a revision and export a readable PDF. Treat slide editing as a separate follow-up. |
| F06 | 2 | Image, video and podcast creation entry points. `W:2uCq7Q` `W:bF7Uy` `W:3h89BO` | Only offer media types supported by the chosen provider. Show progress, cancellation, preview and save. Verify each entry point live before committing. |
| F07 | 2 | Spaces support a dedicated surface, editable content, overlays and templates. `N:EndoSpaceWebView` `N:EndoSpaceOverlayController` `H:hatch-space-edit-resize-handle` `W:BRzeU` `C:hatch_web:spaces_enabled` | Reopen a saved workspace with its associated files. Run any interactive output in isolation with no inherited file or account grants. |
| F08 | Hold | Collaborative sharing, publication, link copying and revocation. `H:hatch-space-sharing-collaborator` `H:hatch-space-share-link-copy` `W:3x1VAI` `H:hatch-manage-artifact-unshare` | A new workspace is private. Test view and edit roles with two identities and confirm a revoked link loses access. Requires a sharing service. |
| F09 | 2 | Connector catalogue, OAuth, custom connectors, scope management and disconnect. `N:ConnectorsManager` `N:HatchConnectorOAuthSession` `W:3881KD` `W:3ycJdA` `W:4wuN8M` | Connect one supported provider read-only, request additional scope only on demand, disconnect and verify pending work no longer has access. |
| F10 | 3 | Mail, notes, calendar, contacts and reminders have distinct local sources and operations. `N:EndoEmailSyncSource` `N:NotesWriter.swift` `N:EndoCalendarSyncSource` `N:EndoContactsSyncSource` `N:ReminderWriter.swift` `N:MailSender.swift` | Start with Outlook calendar lookup and a mail draft. Confirm recipient, body and attachments before send. Map notes and reminders separately to OneNote and To Do where available. |
| F11 | 3 | Requested reads and proactive sharing differ by source. `N:EndoNodeDataSyncCoordinator` `H:hatch-email-background-sync-toggle` `N:Share new messages with` | Offer off, on-request and explicit background modes. Explain whether metadata or content is shared. Turning sync off stops future transfers. |
| F12 | Hold | Mac Messages and WhatsApp integrations, plus separate channel UI. `N:EndoIMessageSyncSource` `N:NodeWhatsAppCommands.swift` `W:E0z3K` `C:hatch_web:hatch_channel_messenger_enabled` `C:hatch_web:hatch_channel_telegram_enabled` | Only expose channels with a supported provider integration. Show read-only limitations. Do not promise access to a personal Apple Messages history on Windows. |

## Browser, computer control and sensitive services

| ID | Phase | Mac evidence and behaviour | Windows acceptance test |
|---|---|---|---|
| B01 | 3 | Built-in browser runtime, optional Chrome extension and profile import UI. `N:BrowserRuntimeDownloader` `N:BrowserNodeChromium` `N:HatchChromeExtensionLink` `N:ChromeProfileImport` | Start with an isolated browser profile and interactive sign-in. Show browser availability and disconnection. Exclude password and cookie import from scope. |
| B02 | 3 | Live browser tasks, multiple windows, take over, give back and stop. `H:hatch-browser-task-banner` `W:3eS8pj` `W:3L27gC` `W:37ahFx` `W:1fzVmt` | Watch a benign test form. Taking over pauses the agent until explicit hand-back. Stopping one task leaves unrelated windows alone. |
| B03 | 3 | App, website and folder blocks, computer-use consent and selected window context. `N:BlockedAppsService` `N:BlockedSitesService` `N:SelectedWindow` `N:ComputerUseAuthorization.swift` | Preflight the target before capture and each action. A block wins over a saved grant. Switching to a different target pauses work before capture or input. |
| B04 | 3 | Screen capture, computer observation, execution, cancellation and picture-in-picture. `N:ScreenCaptureKit` `N:ComputerControlCancellation` `N:ComputerControlPIPController` `N:ComputerActionEvidenceStore` | Start with an explicitly picked window in view-only mode. Later test one permitted app action, visible activity, manual interruption and an independent stop command. |
| B05 | Hold | Background and locked-session components exist, with an internal build flag. `N:BackgroundComputerControl` `N:LockedComputerUseController` `P:ENDOInternalLockedUse` `R:MacOS/EndoLockedUseGuardian` | On Windows lock, pause all local observation and input. Require explicit resume after unlock. Mac availability and eligible accounts need separate verification. |
| B06 | Hold | Program execution activity and Windows container readiness copy. `N:SystemRunActivityLog` `N:SystemRunInvocationWorkspace` `N:Microsoft Execution Container (MXC)` `H:MXC support` | Exclude arbitrary program execution. If revisited, require a separate isolation review and show unsupported environments explicitly. |
| B07 | Hold | VM provisioning, migration, recovery PIN and secure storage. `N:HatchCvmMigrationRunner` `N:HatchCvmSecretVault` `W:20CTSb` `W:1pLPwt` | Keep service-specific recovery in the provider's UI. Do not claim equivalent confidential hosting or account recovery in the independent app. |
| B08 | Hold | Wallet, card flows, order review and checkout approval. `N:CardVaultAddCardFlow` `W:4cl1UY` `W:jB7aB` `H:hatch-purchase-preapproval` | Hand off checkout to the user in a trusted external flow. Never collect payment details in chat or treat a general grant as approval to spend. |

## Support and data

| ID | Phase | Mac evidence and behaviour | Windows acceptance test |
|---|---|---|---|
| S01 | 1 | Data controls, training preference, agent download and reset. `W:3JOFH2` `H:hatch-settings-training-preference-toggle` `W:1grxqb` `W:3IwbOj` | Distinguish clearing local history from provider deletion. Export local data and verify a confirmed reset clears local state, drafts, search and grants. |
| S02 | 2 | Report issue, screenshot or video, optional logs, diagnostics and crash handler. `N:HatchBugReportModel` `W:QfYE3` `W:2og010` `W:1F1YGE` `R:MacOS/EndoCrashpadHandler` | Preview and redact a report, remove an attachment and cancel. Nothing is uploaded on cancellation. Keep text, credentials and raw captures out of routine logs. |
| S03 | 2 | Localised native and web resources. `R:Resources/en-GB.lproj/Localizable.strings` `R:Resources/hatch/i18n/ar_AR.json` `R:Resources/hatch/i18n/en_GB.json` | Check English fallback, long translated strings, pluralisation, local dates, keyboard focus and right-to-left layout. |
| S04 | Hold | Conflicting shared-agent lifecycle copy. `W:4lC0IJ` `W:awvuZ` `W:3m2ffP` | Verify availability with a live eligible account before designing this workflow. Keep it separate from side chats and sharing a space. |

## Windows-specific clues in the Mac package

| Finding | Marker | Interpretation |
|---|---|---|
| Host typography and main-window sizing have separate Windows branches. | `H:__hatchWindowsHost` `H:__hatchWindowsApp` `H:data-hatch-windows-app` `H:HatchWindows` | The main-window path suppresses the mobile layout breakpoint. Test a narrow desktop layout independently from Quick Chat. |
| Startup, microphone, notifications and passkey copy name Windows. | `H:Windows Settings` `H:Windows Hello` `H:On this PC` | Plan Windows-specific permission recovery and a managed-device state. The text does not identify the Windows UI framework. |
| File and computer control have PC-specific permission descriptions. | `N:File access lets` `H:Computer use on this PC` | Give these separate switches. One should never implicitly enable the other. |
| A promotion names a Windows app. | `W:3nqEzF` | This translation key was absent from the inspected HTML. The translation alone says nothing about a download date or public availability. |

# Amused (Unofficial Muse for Windows)

**UNOFFICIAL. This independent project is not made, endorsed or supported by Meta.** It opens [muse.ai](https://muse.ai/) in a dedicated Windows window. Press **Ctrl+Alt+Space** to bring a conversation above another app. Type or dictate a draft, collect files, then choose what to share.

**Version 0.4.1 · Public beta** · [Release notes](docs/releases/v0.4.1.md) · Windows 11 x64 · One unsigned executable · [Privacy](PRIVACY.md) · [MIT licence](LICENSE)

[Get started](#get-started) · [Shortcuts](#windows-controls) · [Privacy](#privacy-and-local-data) · [Troubleshooting](#troubleshooting) · [Build](#build-from-source) · [Contribute](#contributing)

![Amused in dark mode showing a fictional Bristol day trip conversation in an offline demo](docs/images/amused.png)

*Amused in dark mode. The Windows frame is real. The offline demo uses a fictional profile, chat, voice message and task list. The live Muse website may look different.*

The companion opens the official Muse website in Microsoft Edge WebView2. Muse handles sign-in, chat history and replies. The Windows app provides shortcuts, a floating launcher, local dictation, file staging and tray controls. This is an independent project with no affiliation with or endorsement by Meta.

## Get started

### What you need

- Windows 11 on an x64 PC with .NET Framework 4.8 or later.
- The [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/#download). If the runtime is missing, Amused offers to open Microsoft's download page. Choose the Evergreen Runtime.
- Internet access and an account that can use **muse.ai**. Service availability and account permissions still apply.
- For local dictation, a default microphone, Windows microphone access for desktop apps and an installed Windows desktop speech recognizer. You can use the rest of the app without speaking.

### Download and sign in

1. Open [GitHub Releases](https://github.com/paulobrien/amused-muse-windows-unofficial/releases). When a release is available, download **`Amused.exe`** from its assets. If there are no published binaries yet, [build from source](#build-from-source). The source archive excludes generated executables.
2. Put `Amused.exe` in a folder where you want to keep it. The current build is unsigned. If the release includes a SHA-256 checksum, [compare it](#verify-a-download) before running the file.
3. Double-click `Amused.exe`. The app prepares its support files in your Windows profile. There is no app installer, API key or Mac disk image to set up.
4. Sign in on the official website in the app. Confirm that you can see a familiar conversation. The companion uses its own web profile, so a browser sign-in may not carry over.
5. Open **… → About Amused** to check the app version, installed WebView2 version and Microsoft licence.

**One file to copy.** You can move the executable between folders. Preferences and sign-in stay with the Windows user. On another PC, check the prerequisites and sign in again. The app needs a writable Windows profile even when the executable lives on a removable drive.

### Verify a download

Open PowerShell in the folder containing the downloaded file.

```powershell
Get-FileHash -LiteralPath .\Amused.exe -Algorithm SHA256
```

Compare the full hash with the value published for that exact asset and version. If it differs, leave the file unopened and check the release source. A checksum helps identify a particular build. The current executable has no publisher signature.

## Windows controls

<p align="center">
  <img src="docs/images/quick-draft.png" width="55%" alt="Quick draft with a sample question, a hold-to-dictate button and two local files ready to drag">
  <img src="docs/images/menu.png" width="34%" alt="Amused menu with Quick Chat, dictation, launcher, notification and startup controls">
</p>

<p align="center"><em>Quick draft and the Windows menu in dark mode. The screenshots use sample data and example settings.</em></p>

Open **More** with the **…** button in the title bar or **Alt+M** while the page has focus. Right-click the waveform icon in the Windows notification area for the same menu. Drag the empty part of the title bar to move the window. Double-click it to maximise or restore. Maximising leaves room for the Windows taskbar.

| Control | What it does |
| --- | --- |
| **Ctrl+Alt+Space** | Brings the current page into a compact Quick Chat window, pinned by default. Press again while it has focus to hide it. |
| **Expand** | Returns to the full window. Each size and position is remembered separately. |
| **Esc** | Hides Quick Chat when the page has focus. In Quick draft, cancels active dictation or hides the draft. |
| **Quick Chat shortcut…** | Changes or disables the global shortcut. Use Ctrl or Alt with a letter, digit or Space. Shift is optional. |
| **Quick draft & dictation** | Opens a separate editable draft with hold-to-dictate and file staging. |
| **Dictation shortcut…** | Enables a second global shortcut. Choose **Default → Save** for **Ctrl+Alt+D**. Initially off. |
| **Floating launcher** | Shows a movable waveform button above other windows. Initially off. |
| **Hide to tray** | Hides the main window. Click the tray icon or reopen the executable to restore the full window. |
| **Close to tray** | Makes the main window's close button hide the app. Initially off. |
| **Start at sign-in** | Requests launch for the current Windows user from this executable's path. Initially off. Windows startup policy still applies. |
| **Allow notifications** | Allows the Muse site to request notifications. Initially off. Enable before the site asks. |
| **Home** | Navigates to the Muse homepage. Save unfinished work first. |
| **Open in browser** | Opens the homepage in your default browser with its separate sign-in. |
| **Settings** | Changes appearance, pinning, startup visibility and update checks. Includes local sign-out. |
| **Quit Amused** | Ends the app and releases both shortcuts. Prompts before discarding a local draft or staged files. |

### Settings

<img src="docs/images/settings.png" width="410" alt="Amused settings showing appearance, tray startup, window pinning, version checking and local sign-out">

Choose **More → Settings** and click **Appearance** on the right to cycle through **System**, **Light** and **Dark**. Select **Save** to apply changes. The site can override the browser’s preferred colours.

- **Start minimised to tray** hides the main window at launch. Use the tray icon or launch the executable again to show it. Use **Start at sign-in** separately if you want automatic startup.
- **Keep full window on top** and **Keep Quick Chat on top** work independently. Only Quick Chat is pinned by default.
- **Check now** queries this project's public GitHub releases, including betas. **Check GitHub daily for updates** is on by default. Turn it off in **More → Settings** and choose **Save** to stop automatic checks. Upgrades keep your saved setting, including an off setting saved by v0.4.0. Use **View releases** to download a newer build yourself.
- **Sign out…** asks before clearing this app's cookies, cache and site storage. It closes the page and removes the local Quick draft on confirmation. Save your work first. Your online chats, other browsers and window preferences remain unchanged.

### Quick Chat and Quick draft

**Quick Chat** resizes the existing web view. If you were looking at Settings, it opens Settings. Select a conversation first if you want to pick up a chat elsewhere. Switching window sizes keeps the page and its current draft in place.

**Quick draft** is a local scratchpad. For example, you can prepare a question about meeting notes while another application is open.

1. Choose **More → Quick draft & dictation**. Type the question or hold **Hold to dictate**, wait for **Listening**, speak and release.
2. Edit the transcription. Add your notes with **Add files** or drag them onto the draft.
3. Select **Copy text**, then **Open Quick Chat**. Choose the intended conversation, paste the text and drag in any files you want to share.
4. Review the message on the website before sending. You can also paste copied text into another application.

Closing Quick draft hides it for the rest of the session. If you choose **Quit Amused** with draft text or staged files, choose **No** to keep working or **Yes** to discard them. This works even when the draft is hidden. The prompt covers Quick draft only. Save any unsent text on the website separately. Removing a staged file or choosing **Clear** leaves the original file on disk.

### Dictation and microphone access

| Local dictation | Website microphone |
| --- | --- |
| Uses the installed Windows speech recognizer to put editable text in Quick draft. | A foreground microphone request from muse.ai opens a separate Windows confirmation. |
| Hold the button or your configured shortcut. Releasing it or switching away finishes the hold. Each hold lasts up to 60 seconds. | Granting access allows the website to receive audio. **Stop mic** offers to reload the page to end access. Save unsent input first. |
| Press **Esc** to cancel. The companion sends no dictation audio to Muse. | The button stays visible while approval is active. Hiding to the tray is blocked during the grant. |

Use **Stop mic** before switching from a website microphone grant to local dictation. The global shortcut opens Quick draft for review. You choose where to paste the text.

### Files, launcher and alerts

- **Floating launcher.** Click for Quick Chat, drag to reposition, right-click for the menu or drop files to open Quick draft. The launcher remembers its position.
- **Local staging.** Add up to ten supported files. Folders, duplicate paths, executable files, network drives and file-system links are skipped. The draft holds references to the originals.
- **Sharing.** Dropping a file directly on the loaded muse.ai page can give the website access immediately, even before you send a message. This applies to files from Explorer and Quick draft. If the page ignores the drop, use its attachment picker. The Windows host disables external page drops on other sites and in pop-ups.
- **Saving.** Supported downloads from the active Muse page open a Windows save dialog. Choose an unused filename with the original extension. For other downloads, use your browser.
- **Alerts.** Background web notifications mark the tray icon and update the tray tooltip and launcher badge. The count resets when you return to Amused. It counts notifications received by this app, so it can differ from unread chats on the service. For non-silent alerts, Windows can offer **Open Amused**, **Quick Chat** and **Dismiss** while Amused runs. If Windows cannot show the interactive alert, Amused tries a tray balloon. Alerts omit chat content.

<details>
<summary>File extensions supported by local staging and the Windows save dialog</summary>

| Type | Extensions |
| --- | --- |
| Text and data | `.txt`, `.md`, `.csv`, `.tsv`, `.json` |
| Documents | `.pdf`, `.docx`, `.xlsx`, `.pptx` |
| Images | `.jpg`, `.jpeg`, `.png`, `.webp`, `.gif` |
| Audio and video | `.mp4`, `.m4a`, `.mp3`, `.wav`, `.webm` |

The website applies its own file and size limits. See the [Windows file checks](host/PadControls.cs).

</details>


## Voice messages and conversation mode

**If the meter moves but Muse stays quiet**, look at the controls inside the chat. In the web composer tested with this build, the microphone starts a voice message. Press the page's **Send** button when you finish speaking. Pausing alone leaves the message unsubmitted.

| Goal | Control to use |
| --- | --- |
| Send a spoken message | Use the microphone in the web composer, speak, then select **Send** inside the page. |
| Talk back and forth | Select **Call** (the phone icon) at the top right of the chat where available. A tester confirmed two-way conversation on a previous build. **Ctrl+Alt+Space** brings the page forward. Start the call inside the page. There is no dedicated call shortcut. [Meta's voice mode guide](https://www.meta.com/help/superintelligence/1331373868832401/) describes limited availability. The Windows companion cannot enable a mode the website does not offer. |
| Edit words before sharing | Choose **Quick draft & dictation**. Review the text, copy and paste it, then send it yourself. |
| Revoke the website's microphone access | Use **Stop mic** in the Windows title bar. Confirming it reloads the page. It never submits a recording. |

The first eligible microphone request asks for your approval. **Yes** covers subsequent user-initiated requests in the active muse.ai window for this session. **No** leaves access off. The host keeps approval in memory. Confirming **Stop mic**, leaving muse.ai, losing the web view or quitting the app clears it. The next eligible request prompts again. Changing conversation or reloading the same site does not by itself revoke approval.

## Privacy and local data

The app opens the live website in a dedicated WebView2 profile. Read the [privacy notice](PRIVACY.md). To clear the local web session, use **More → Settings → Sign out…**. Use the site’s account controls to manage sessions on other devices. Closing the app normally preserves the session. Treat the browser profile as private.

| Location under `%LOCALAPPDATA%\MuseWindowsCompanion\` | Contents |
| --- | --- |
| `Web\` | WebView2 profile, including sign-in state, cookies and site storage |
| `windows.xml` | Window placement, shortcuts, tray behaviour, appearance, launcher, notification and update preferences, last check time |
| `Components\` | Copies of embedded WebView2 support libraries. The loader verifies and repairs these at startup. |
| `last-error.txt` | Latest startup or main-process failure, if recorded. Contains a timestamp, app version, failure stage and any exception type and error code. |
| `PublicTest\` | Separate WebView2 data folder used for the signed-out smoke checks |

**Start at sign-in** writes a value named `MuseWindowsCompanion` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. The setting is per Windows user.

The connected host disables WebView2 host objects, web messaging, password autosave and general autofill. It does not inject scripts into the interactive site or inspect the conversation DOM. Navigation is limited to the configured HTTPS destinations for Muse and sign-in providers. The host denies camera and screen permissions. The site still processes information you share with it under its own policies.

## Updating and uninstalling

- **Switch from an earlier build.** If you enabled **Start at sign-in**, disable it in the old copy. Quit it from the tray, launch `Amused.exe` and re-enable startup if desired. Amused keeps the same Windows preferences and web profile.
- **Update in place.** Save any draft, choose **More → Quit Amused**, then replace the old executable with the new one. Check **About Amused** after reopening. The daily check only announces newer versions. Downloads and installation are manual.
- **Move the app.** Turn off **Start at sign-in** before moving the file and enable it from the new location if desired. An older development build and the release share a profile and a single-instance signal. Quit the running copy before switching.
- **Remove the app.** Sign out locally, turn off **Start at sign-in**, quit from the menu, then delete `Amused.exe`. If you also want to clear the local session and preferences, remove only `%LOCALAPPDATA%\MuseWindowsCompanion` after quitting. That removes local data for all companion builds under that Windows user. It leaves your online account and downloaded documents in place.

## Troubleshooting

| Symptom | What to try |
| --- | --- |
| Double-clicking brings up an old version | Find the waveform icon in the notification area, choose **Quit Amused** and launch the intended file again. |
| Amused cannot start | Check for the WebView2 Runtime, free disk space and write access to your local app data. Check `last-error.txt` if present. |
| A page fails or the browser stops | A failed homepage connection gets up to three automatic retries. When offline, Amused waits for connectivity. For other failures, choose **Retry**. The host opens the homepage and recreates the web view if necessary. It avoids reloading a working chat on a brief WebView2 stall. |
| Sign-in works in a browser only | Use **Open in browser** if a provider requires it. The two profiles keep separate sessions. Never copy cookies into the app. |
| A shortcut is unavailable | Pick a different key combination. Quick Chat and dictation need different bindings. Check for another app using the same keys. |
| Local dictation hears nothing | Check the default input, desktop microphone permission and installed Windows speech language. Release an existing website mic grant first. Try typing into Quick draft to check the editor separately. |
| Release feed is not public yet | GitHub did not return a public releases feed. Check the repository link. Private repositories require a public release source before anonymous checks can work. |
| No alert appears | Enable **Allow notifications** before the site asks. Check Windows notification settings and Do Not Disturb. The website must issue a notification while the companion runs. |
| A file will not attach | Check its extension and location, then try the website's own file picker. Dropping onto an authentication page is disabled. |
| The app stays open after closing | Check **Close to tray**. If web microphone access is approved, **Stop mic** or **Quit Amused** ends access. |

## Build from source

Open PowerShell in the repository root, the folder containing `host` and `tools`. Close any running copy of the executable you plan to rebuild using its tray menu. For a standard release you need the Windows prerequisites above, **Python 3.11+** on PATH as `python` and the x64 .NET Framework compiler at `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. The build uses the framework's `System.Speech` assembly and Windows Runtime metadata under `%WINDIR%\System32\WinMetadata`.

The [build script](tools/build_preview.py) uses the Python standard library. It downloads Microsoft.Web.WebView2 **1.0.3537.50** from NuGet on first use and verifies the pinned SHA-256. For an offline build, supply the matching package as `WebView2.nupkg` in the repository root. The normal release build needs no Mac image, Node.js, 7-Zip or .NET SDK.

### Build the Windows app

From a fresh checkout or extracted source archive, run the following commands. The build writes the executable and checksum to the `release` folder.

```powershell
python --version
python -B tools/build_preview.py --release
if ($LASTEXITCODE -ne 0) { throw 'Release build failed' }
$hash = (Get-FileHash -LiteralPath .\release\Amused.exe -Algorithm SHA256).Hash
if ((Get-Content -LiteralPath .\release\Amused.exe.sha256) -ne "$hash  Amused.exe") { throw 'Checksum mismatch' }
```

Double-click `release\Amused.exe` to run your build. To develop with separate libraries, run `python -B tools/build_preview.py --connected-only` and launch `build\AmusedConnected.exe`. Both use the same web profile and single-instance lock. Quit one before launching the other.

### Build options

Use the explicit flag you need. **Running the script without a flag also builds the optional offline lab and requires the Mac image.**

| Flag | Output | Purpose |
| --- | --- | --- |
| `--release` | `release\Amused.exe` | Single executable with embedded libraries, icon and licences. Also writes `Amused.exe.sha256` for verification |
| `--connected-only` | `build\AmusedConnected.exe` | Development host with adjacent DLLs |
| `--shell-test` | `build\ShellCheck.exe` and `build\ProfileCheck.exe` | Isolated Windows tests and a two-process browser storage check |
| `--host-only` | Both development hosts | Recompile using previously restored SDK files and extracted lab assets |

### Run the checks

**Offline checks.** For a one-command build and test in PowerShell 7, run `./tools/verify_release.ps1` from the repository root. This is the same script used on GitHub. To run the tests separately after building the release, use the commands below. It checks permissions, navigation, recovery, file handling, preferences, update rules, notification actions and repair of a damaged test copy of the WebView2 loader.

```powershell
python -B tools/build_preview.py --shell-test
if ($LASTEXITCODE -ne 0) { throw 'Test build failed' }
$test = Start-Process -FilePath .\build\ShellCheck.exe -ArgumentList '--ci' -WindowStyle Hidden -Wait -PassThru
Get-Content -LiteralPath .\build\ShellCheck\result.txt
if ($test.ExitCode -ne 0) { throw 'Offline checks failed' }
```

**Full desktop tests.** Use an interactive Windows desktop with a speech recognizer and a text-to-speech voice. This includes the offline checks above. The tests open temporary windows, register temporary shortcuts and use synthetic audio and separate WebView2 profiles. The second test checks that one process can read a sample value written by another.

```powershell
$test = Start-Process -FilePath .\build\ShellCheck.exe -WindowStyle Hidden -Wait -PassThru
Get-Content -LiteralPath .\build\ShellCheck\result.txt
if ($test.ExitCode -ne 0) { throw 'Shell checks failed' }

$run = [guid]::NewGuid().ToString('N')
foreach ($mode in 'write','read') {
    $probe = Start-Process -FilePath .\build\ProfileCheck.exe -ArgumentList @($mode,$run) -WindowStyle Hidden -Wait -PassThru
    if ($probe.ExitCode -ne 0) { throw "Profile $mode failed" }
}
```

**Release checks.** Run the following against the packaged executable. The two smoke tests need internet access. They use a signed-out InPrivate profile.

```powershell
foreach ($arg in '--check-runtime','--check-policy','--smoke','--smoke --retry') {
    $check = Start-Process -FilePath .\release\Amused.exe -ArgumentList $arg -WindowStyle Hidden -Wait -PassThru
    if ($check.ExitCode -ne 0) { throw "$arg failed with exit code $($check.ExitCode)" }
}
```

The first two switches check runtime availability and navigation policy. The smoke tests load the public homepage. The retry check starts with an uninitialised control and exercises the replacement path.

Follow the [beta test checklist](docs/beta-checklist.md). Before publishing a build, test the actual executable in an otherwise empty folder. Verify first launch, relaunch, shortcut conflicts, a real microphone grant and revocation, file uploads and exports with sample data, notifications and switching between displays. Automated tests cannot establish how every account, provider, speech device or Windows policy behaves.

## How it works

The release is an x64 C# WinForms application. Windows owns the native controls. WebView2 renders the site. A second launch signals the existing process to restore the window. The host never needs a copy of the Mac application to run the connected experience.

| Source | Responsibility |
| --- | --- |
| [Release.cs](host/Release.cs) | Version metadata, dependency checks, local component cache and startup diagnostics |
| [Connected.cs](host/Connected.cs) | WebView2 profile, navigation, sign-in pop-ups, recovery and single-instance startup |
| [WindowsShell.cs](host/WindowsShell.cs) | Shortcuts, tray, launcher, notification state, settings and window placement |
| [Chrome.cs](host/Chrome.cs) and [CompanionMenus.cs](host/CompanionMenus.cs) | Window frame, theme, menus and native dialogs |
| [DraftPad.cs](host/DraftPad.cs), [PadControls.cs](host/PadControls.cs) and [Launcher.cs](host/Launcher.cs) | Editable drafts, speech recognition, file staging and floating controls |
| [WebFeatures.cs](host/WebFeatures.cs) | Web permission decisions, exports and site notifications |
| [Settings.cs](host/Settings.cs) | Native preferences, release checks, draft confirmation and local sign-out |
| [Recovery.cs](host/Recovery.cs) | Homepage retry, theme preference and web data clearing |
| [Alerts.cs](host/Alerts.cs) | Windows notification buttons and fallback |
| [ShellCheck.cs](tools/ShellCheck.cs) | Isolated desktop regression tests and synthetic screenshots |

### Current limits

The companion relies on the live website for account services. It has no independent conversation database, native Muse calling service, background agent or desktop automation engine. Authentication pop-ups, uploads, voice availability and notification delivery can vary. Update checks are optional. Amused cannot install an update or start a call automatically.

## Offline compatibility lab

<details>
<summary>Build the optional research host for the Mac desktop interface</summary>

This experiment runs locally supplied Muse 16.1 web resources in a separate WebView2 profile under `%LOCALAPPDATA%\MuseWebPreview`. The lab has no live account integration, message delivery or service sync. Use sample text only. Its local profile may retain state.

You need a compatible image at `resources\Muse-16.1.dmg` and 7-Zip with HFS+ support on PATH as `7z` or `7zz`. The build checks the pinned image hash and extracts 56 files under `build\web`. Keep the development DLLs and web directory beside the preview executable.

```powershell
python -B tools/build_preview.py
if ($LASTEXITCODE -ne 0) { throw 'Lab build failed' }
foreach ($arg in '--smoke','--composer-test') {
    $check = Start-Process -FilePath .\build\MusePreview.exe -ArgumentList $arg -WindowStyle Hidden -Wait -PassThru
    if ($check.ExitCode -ne 0) { throw "$arg failed with exit code $($check.ExitCode)" }
}
```

Open `build\MusePreview.exe`. Try **Settings** and **Switch theme**. From Chat, choose **Quick draft**, enter sample text and select **Insert into preview**. The [preview host](host/Preview.cs) calls the original local composer callback. The lab checks whether the text appears in the editor. The connected app uses manual paste. The Library screen can stall without service data.

The [local startup script](host/boot.js) supplies presentation settings. The preview intercepts requests at a local virtual origin, blocks external connections and denies device permissions to the page. Keep the image, extracted assets and generated captures out of public releases.

</details>

### Research notes

- [Design alternatives and Mac comparison guide](docs/design-notes.md)
- [Account integration and test evidence](docs/integration.md)
- [Feature comparison checklist](docs/parity.md)
- [Desktop interface inventory](docs/desktop-interface.md) and [native type catalogue](docs/native-types.csv)

## Contributing

For bug reports, include the version from **About Amused**, Windows version, WebView2 version, the smallest reproducible steps and expected versus actual behaviour. Say whether it happened in the connected app, Quick draft or the offline lab. Use synthetic examples. Omit account details, conversation history, sign-in codes, browser profiles and private documents.

For changes, keep the connected and offline hosts separate. Include tests for changes to permission handling, profile isolation and file transfer. Describe which checks ran and any manual steps still needed. Use sample data for screenshots.

### Preparing a release

1. Update version metadata in [Release.cs](host/Release.cs) and this guide together. Add release notes in `docs/releases/vX.Y.Z.md` matching the tag, following [the v0.4.0 example](docs/releases/v0.4.0.md).
2. Build from a clean checkout and run the checks above. Verify that **About Amused** and the executable's file properties match the release tag.
3. Inspect the staged file list and diff. Exclude disk images, extracted resources, profiles, private test captures, local credentials and generated build folders. The README images use simulated data. Regenerate them with `.\build\ShellCheck.exe --screenshots` after building the tests, review the files in `build\ShellCheck` and copy only the four intended PNGs into `docs/images`. The main image uses [this offline page](tools/sample-chat.html).
4. Review the [Windows beta workflow](.github/workflows/release.yml). Pull requests and pushes to `main` build and check the project. A **pushed version tag** matching the compiled version (for example `v0.4.0`) rebuilds the app, checks it and publishes an unsigned GitHub prerelease directly with `Amused.exe` and `Amused.exe.sha256`. Push a tag only after completing the manual checks. The workflow needs permission to create releases.
5. When maintaining a fork, change the repository in [Settings.cs](host/Settings.cs) and the download link above before distribution. The default update source is `paulobrien/amused-muse-windows-unofficial`.

## Licence and attribution

The [MIT licence](LICENSE) covers original project code. The Microsoft WebView2 SDK licence is bundled with the executable under **More → About Amused → WebView2 licence**. Third-party services, trademarks and software retain their own terms. The companion release contains no extracted Mac interface or Mac application binary.

**Amused is UNOFFICIAL. Meta does not make, endorse or support this project.**

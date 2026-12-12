# Privacy notice for Amused (Unofficial Muse for Windows)

**UNOFFICIAL Windows companion · Version 0.4.1**

Amused is an independent desktop app. Meta does not make, endorse or support it. The Windows companion has no analytics service, crash upload or developer-operated account server. Using the website inside Amused still involves network requests and local browser storage.

## What leaves this PC

- **Website and sign-in.** WebView2 loads [muse.ai](https://muse.ai/). The website and the sign-in services you choose receive your requests and handle authentication, messages and service data under their own terms. The Windows app does not read your chat history from the page. The browser runtime and Windows may independently contact their providers.
- **Audio.** If you approve a website microphone request, Muse can receive audio. Approval lasts for the session on muse.ai. **Stop mic** revokes it and reloads the page. Leaving the site or quitting also clears the grant. **Hold to dictate** in Quick draft uses the installed Windows recognizer locally. Amused does not forward that audio to Muse.
- **Files and drafts.** Quick draft holds text and paths in memory. Copying text places it on the Windows clipboard, where clipboard history or sync may apply. Selecting a file on the website or dropping one onto it can share it immediately. Downloads stay where you save them.
- **Updates.** By default, Amused requests public release metadata from GitHub on first launch and once a day while running. **Check now** also sends this request. GitHub receives the network address and a user agent containing the Amused version. The request uses no Muse cookies, account information or chat content. To opt out, disable **Check GitHub daily for updates** in **More → Settings** and choose **Save**. Existing preferences are respected. Viewing releases opens your browser. See [GitHub's privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).
- **Issue reports.** Assume GitHub issues are public. Use fictional examples. Never post cookies, sign-in codes, account information, private files, profile folders or personal screenshots.

## What stays on Windows

Amused stores its browser profile, preferences, support libraries and a minimal local failure record under `%LOCALAPPDATA%\MuseWindowsCompanion`. The profile can contain cookies, cached content and browser storage. Preferences include window placement, shortcuts and optional features. The failure record contains a timestamp, version, stage and error type or code when available. See the [file list](README.md#privacy-and-local-data).

**Start at sign-in** stores the executable path in the current user's Run key. **Allow notifications** is off by default. Alerts use generic text and can appear on the lock screen or in notification history according to Windows settings. When attempting to display a toast, Amused registers its display name under `HKCU\Software\Classes\AppUserModelId\Amused.Unofficial.MuseCompanion`. That label may remain after uninstall.

## Clear your session

1. Save any unsent work. Close sign-in windows. Use the website's account controls if you also need to end sessions on the service.
2. Select **More → Settings → Sign out…** and confirm. Amused leaves the page, clears the dedicated WebView2 browsing data, then opens the homepage again. The new page can set fresh cookies. Check that you are signed out. If clearing fails, your local draft remains available. Use the site’s sign-out option.
3. To remove preferences and browser files as well, disable **Start at sign-in**, choose **Quit Amused** and follow the [removal instructions](README.md#updating-and-uninstalling).

Local clearing leaves your online account, chats, saved downloads, clipboard, notification history and other browser profiles alone. The separate [offline lab](README.md#offline-compatibility-lab) has its own local profile. It is absent from the release executable.

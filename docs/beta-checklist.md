# Amused (Unofficial Muse for Windows) v0.4.1 beta checks

**UNOFFICIAL Windows companion.** Run the [build and test commands](../README.md#run-the-checks) against the candidate to be shared. Use a test account and disposable sample files. Never publish a profile, private screenshot, URL containing account data or sign-in code.

## Local regression results

- [x] The isolated Windows shell suite passed 95 checks (including 38 offline CI checks) at 100%, 150% and 200% layout scales on one PC. Test scale overrides exercise layout calculations on the same desktop.
- [x] On a 3120 × 2080 display, the maximised client matched the 3120 × 1984 work area at startup, via the maximise button, after a title-bar double-click and on return from Quick Chat. The restore checks verified the original window bounds. Offline tests simulated a secondary monitor with space reserved on each edge and with no reserved space.
- [x] Synthetic speech populated Quick draft. Microphone policy tests covered repeated approval, revocation, navigation and prompt cancellation.
- [x] An offline HTML file input accepted a synthetic file and WebView2 downloaded matching bytes. Local file filtering and download name checks passed.
- [x] Two separate processes preserved an isolated storage value. Clearing browsing data removed a synthetic cookie. Cancelling quit and simulating a sign-out failure both retained a hidden draft. A successful sign-out removed it.
- [x] Update checks defaulted to on for new and legacy profiles without a saved choice. Both off and on settings survived a restart of the preferences loader. Unreadable preferences suppressed automatic requests.
- [x] Settings round trips, alert action XML, release version filtering, update scheduling and retry limits passed offline checks.
- [x] The separate offline lab loaded and accepted a synthetic draft in its composer.

An earlier build was independently used to sign in, reopen existing chats after relaunch, send a voice message and have a two-way conversation. Repeat these on the release candidate.

## Before wider distribution

- [ ] On a second Windows 11 x64 PC, verify the checksum. Launch the executable from an empty folder. Confirm the version in About Amused and test sign-in, relaunch, local sign-out and sign-in again.
- [ ] Record a harmless test phrase using the web microphone. Choose Send. Repeat without a second approval prompt. Use Stop mic and verify the next request prompts. Try denying it.
- [ ] Start a conversation with the phone icon. Check microphone input, spoken replies, interruptions, ending the call and switching to local dictation.
- [ ] Attach a fictional text file via drag and via the picker. Check a real download, cancellation and refusal to overwrite a file.
- [ ] Allow notifications, move Amused to the background and trigger a test alert. Check Open Amused, Quick Chat, Dismiss, badges, silent alerts and disabling notifications.
- [ ] Try two displays with different scale settings. Maximise and restore on each display, checking the taskbar and message box remain visible. Move Quick Chat and the launcher, disconnect one display and reopen. Confirm system and explicit themes, pinning, shortcut conflicts, tray startup and launch at sign-in.
- [ ] Launch while offline and restore the network. Check that an already loaded chat with unsent text survives a connection change.
- [ ] Validate the GitHub build on a branch before tagging. Check for updates after a public release exists. Compare the downloadable binary to the published checksum.

Record the build hash, Windows and WebView2 versions, pass or fail and any limitations with each test run.

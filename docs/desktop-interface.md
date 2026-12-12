# Muse 16.1 desktop interface inventory

Generated with `python tools/analyse_muse.py` from the pinned image and three offline WebView2 snapshots. See [interpretation and integration plan](integration.md) and the [native catalogue](native-types.csv).

The x86-64 slice yielded 2,690 named Endo types. All 126 JS desktop members were callable in all three samples. 27 have a matching direct call fragment in the Mac binary. The parser identified 189 distinct literal action names across 7 modules that reference the desktop dispatcher. 4 call sites could not be resolved statically.

## Selected native states

Names come from Swift field descriptors. Declaration order does not establish the order of execution.

| Enum | Cases |
|---|---|
| `AuthBrowserPurpose` | login, handoff, recovery |
| `AuthBrowserPresentation` | preloading, hidden, visible |
| `HatchWebAccountReason` | session, entitlement, activation |
| `HatchAccountDestination` | webFlow, checkpoint, signIn, checking, unavailable, application |
| `HatchWebAccountOutcome` | admitted, requiresFlow, checkpoint, unavailable |
| `HatchWebSessionRecovery.Outcome` | userAction, unavailable, nativeRejected, published, cancelled |
| `HatchConnectionStatus` | error, disconnected, connecting, connected |
| `HatchEmbedSurface` | fullApp, thread |
| `AppearanceMode` | system, light, dark |
| `QuickChatLayout` | bottom, center |
| `HotkeyBinding` | optionSpace, doubleTapOption, controlSpace, custom, none |
| `ShortcutOptionPolicy.Lane` | quickAccess, pushToTalk, dictationHold, dictationToggle |
| `VoiceCallShortcutBinding` | optionCommandSpace, custom, none |
| `EndoDictationSnapshot.Phase` | preparing, recording, finishing, terminal |
| `DictationStartMode` | hold, doubleTapHold, chordHold, capsLock, toggle, doubleTapToggle, chordToggle, capsLockToggle, menu, composer, pushToTalk |
| `VoiceCallBotState` | unknown, ambient, listening, thinking, responding |
| `VoiceCallSessionPolicy.JoinState` | notSent, inFlight, answered, failed |
| `FirstRunCapability` | quickAccess, microphone, files, controlApps, seeScreen, sendMessages |
| `FirstRunScreen` | computerUse, fileAccess, apps, dictation |
| `FirstRunGrantState` | notDetermined, waiting, promptPending, granted, denied, restartRequired |
| `SystemPermissionState` | granted, notDetermined, denied, restartRequired |

## WebView2 evidence

Actions are unique names observed up to each snapshot. No arguments were recorded. A recorded action establishes only that the page emitted it.

- **smoke** — 13 controls. debugLog, ready, onboardingEvent, bootSkeletonVisible, windowDragRegions, modelLockState, chatThemeChanged, unreadBadge, clearReplyContext, approvalStatus, connectionState
- **settings** — 30 controls. debugLog, ready, onboardingEvent, bootSkeletonVisible, windowDragRegions, modelLockState, chatThemeChanged, unreadBadge, clearReplyContext, approvalStatus, connectionState, accountsCenterEntrypointRequest
- **theme** — 30 controls. debugLog, ready, onboardingEvent, bootSkeletonVisible, windowDragRegions, modelLockState, chatThemeChanged, unreadBadge, clearReplyContext, approvalStatus, connectionState, accountsCenterEntrypointRequest, settingsThemeChanged, themeChanged

## Desktop contract

The groups are suggested by name matching. Review assignment before implementation. For host calls, direct means a call fragment, name means a matching identifier, and dash means neither. For web messages, the native column tests names only. A match does not establish a working handler. JS parameter counts are declared arguments of inline functions only. Keys come from literal object properties. An ellipsis indicates a spread. Values, service details and sensitive argument shapes are omitted. Counts are lower bounds because indirect, computed and separate named channels may be missed.

| Area | Native types | Host to page | Page to host | Seen actions |
|---|---:|---:|---:|---:|
| Account and service | 684 | 46 | 48 | 2 |
| Voice and dictation | 342 | 13 | 32 | 0 |
| Files and connectors | 341 | 10 | 23 | 0 |
| Browser and control | 406 | 18 | 35 | 0 |
| Windows and preferences | 171 | 11 | 17 | 5 |
| Chat and work | 143 | 13 | 14 | 3 |
| Onboarding and support | 93 | 5 | 11 | 2 |
| Other | 510 | 10 | 9 | 2 |

### Account and service

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `disconnect` | direct | callable | — |
| Host → page | `ensureLiveConnection` | direct | callable | — |
| Host → page | `flushCvmEvents` | name | callable | — |
| Host → page | `getConnectionHealth` | name | callable | — |
| Host → page | `logNativeCvmChipBudget` | name | callable | — |
| Host → page | `logNativeCvmOutcome` | direct | callable | — |
| Host → page | `maintainRecoveryEndpoint` | — | callable | — |
| Host → page | `onNativeActivationControlDrawn` | name | callable | — |
| Host → page | `onNativeActivationControlPress` | name | callable | — |
| Host → page | `provideAccountsCenterEntrypoint` | name | callable | — |
| Host → page | `provideAccountsCenterLink` | name | callable | — |
| Host → page | `provideCardFillRequest` | name | callable | — |
| Host → page | `provideConnectionCommand` | name | callable | — |
| Host → page | `provideCvmDerivedKey` | name | callable | — |
| Host → page | `provideCvmFirstKeyWait` | name | callable | — |
| Host → page | `provideCvmHostDataPin` | name | callable | — |
| Host → page | `provideCvmKeyDisclosure` | name | callable | — |
| Host → page | `provideCvmLease` | — | callable | — |
| Host → page | `provideCvmPinChange` | name | callable | — |
| Host → page | `provideCvmProvisioningPins` | name | callable | — |
| Host → page | `provideCvmSwitch` | name | callable | — |
| Host → page | `provideCvmValueProps` | name | callable | — |
| Host → page | `provideCvmWaitlist` | name | callable | — |
| Host → page | `provideGatewayRecovery` | name | callable | — |
| Host → page | `provideMuseWalletAddCard` | name | callable | — |
| Host → page | `provideMuseWalletCards` | name | callable | — |
| Host → page | `provideMuseWalletEditCard` | name | callable | — |
| Host → page | `providePasskeyUpsellResult` | name | callable | — |
| Host → page | `provideRecoverySecret` | name | callable | — |
| Host → page | `provideSessionRecovery` | name | callable | — |
| Host → page | `provideSubscription` | name | callable | — |
| Host → page | `provideSubscriptionOffer` | name | callable | — |
| Host → page | `provideTokenRefresh` | name | callable | — |
| Host → page | `provideVestaAuth` | name | callable | — |
| Host → page | `provideVmRecovery` | name | callable | — |
| Host → page | `provideVmToken` | — | callable | — |
| Host → page | `provideVmWake` | — | callable | — |
| Host → page | `reconnect` | name | callable | — |
| Host → page | `recoverAfterNativeReconnect` | direct | callable | — |
| Host → page | `recoverConnection` | name | callable | — |
| Host → page | `setAutomaticVmWakeAllowed` | direct | callable | — |
| Host → page | `setCvmMigrationStatus` | name | callable | — |
| Host → page | `setCvmReplacementState` | name | callable | — |
| Host → page | `setVmList` | — | callable | — |
| Host → page | `startCvmSwitch` | — | callable | — |
| Host → page | `updateToken` | name | callable | — |
| Page → host | `accountsCenterEntrypointRequest` | name | emitted | — |
| Page → host | `accountsCenterLinkRequest` | name | static | — |
| Page → host | `authorizeCvmKeyDisclosure` | name | static | — |
| Page → host | `cardFillRequest` | — | static | — |
| Page → host | `clearRecoverySecret` | name | static | — |
| Page → host | `connectionCommand` | name | static | — |
| Page → host | `connectionState` | name | emitted | — |
| Page → host | `cvmActivationFailed` | name | static | — |
| Page → host | `cvmArrivalEventDismiss` | name | static | — |
| Page → host | `cvmPinChangeFinished` | name | static | — |
| Page → host | `cvmPinChangeOutcome` | name | static | — |
| Page → host | `cvmReplacementRetry` | name | static | — |
| Page → host | `cvmSwitchMigrate` | name | static | — |
| Page → host | `cvmSwitchSubscriptionEndedDismiss` | name | static | — |
| Page → host | `cvmSwitchUpgradeReadyDismiss` | name | static | — |
| Page → host | `cvmValuePropsRequest` | name | static | — |
| Page → host | `cvmWaitlistRequest` | name | static | — |
| Page → host | `deriveCvmKey` | name | static | — |
| Page → host | `gatewayRecoveryNeeded` | name | static | — |
| Page → host | `getRecoverySecret` | name | static | — |
| Page → host | `leaseCvm` | — | static | — |
| Page → host | `logout` | name | static | — |
| Page → host | `museWalletAddCardRequest` | name | static | — |
| Page → host | `museWalletCardsRequest` | name | static | — |
| Page → host | `museWalletEditCardRequest` | name | static | — |
| Page → host | `openCvmPinChange` | name | static | — |
| Page → host | `openCvmSwitch` | — | static | — |
| Page → host | `openLoginItemSettings` | name | static | — |
| Page → host | `readCvmHostDataPin` | name | static | — |
| Page → host | `readCvmProvisioningPins` | name | static | — |
| Page → host | `readRecoverySecretForPinChange` | name | static | — |
| Page → host | `recoverAccountSession` | name | static | — |
| Page → host | `refreshToken` | name | static | — |
| Page → host | `removeImportedVaultPasswords` | name | static | — |
| Page → host | `requestSubscription` | name | static | — |
| Page → host | `requestVmToken` | — | static | — |
| Page → host | `resolveCvmFirstKeyWait` | name | static | — |
| Page → host | `retireCvmProvisioningPins` | name | static | — |
| Page → host | `revalidateAccount` | name | static | — |
| Page → host | `saveVaultPasswords` | name | static | — |
| Page → host | `selectVm` | — | static | — |
| Page → host | `setNativeActivationControl` | name | static | — |
| Page → host | `skipVaultPasswords` | name | static | — |
| Page → host | `storeRecoverySecret` | name | static | — |
| Page → host | `subscriptionOfferRequest` | name | static | — |
| Page → host | `vestaAuth` | name | static | — |
| Page → host | `vmRecoveryRequest` | name | static | — |
| Page → host | `vmWake` | name | static | — |

### Voice and dictation

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `endWebVoiceCall` | — | callable | — |
| Host → page | `onDictationUpdate` | direct | callable | 1 arg |
| Host → page | `provideTts` | — | callable | 2 args |
| Host → page | `setDictationMicLevel` | direct | callable | 1 arg |
| Host → page | `setDictationSettings` | direct | callable | 1 arg |
| Host → page | `setNativeVoiceCallAgentLevel` | name | callable | — |
| Host → page | `setNativeVoiceCallState` | name | callable | — |
| Host → page | `setNativeVoiceCaptions` | name | callable | — |
| Host → page | `setWebVoiceCallActive` | — | callable | — |
| Host → page | `setWebVoiceCallMuted` | — | callable | — |
| Host → page | `setWebVoiceCallRail` | — | callable | — |
| Host → page | `setWebVoiceCallSpeakerMuted` | — | callable | — |
| Host → page | `startWebVoiceCall` | — | callable | — |
| Page → host | `cancelDictation` | name | static | … |
| Page → host | `cancelVoiceCall` | name | static | … |
| Page → host | `openDictationPermissionSettings` | name | static | permission |
| Page → host | `refreshDictationSettings` | name | static | — |
| Page → host | `registerDictationComposer` | name | static | composerId |
| Page → host | `setDictationAutoSend` | name | static | enabled |
| Page → host | `setDictationInputDevice` | name | static | uid |
| Page → host | `setDictationMuteCues` | name | static | enabled |
| Page → host | `setDictationStreaming` | name | static | enabled |
| Page → host | `setNativeVoiceIntroOpen` | name | static | open, generation |
| Page → host | `setVoiceCallAvatarAnchor` | name | static | rect, … |
| Page → host | `setVoiceCallChatOnScreen` | name | static | onScreen, … |
| Page → host | `setVoiceCallEmbodimentEnabled` | name | static | enabled, … |
| Page → host | `setVoiceCallInsets` | name | static | top, bottom, left, right, … |
| Page → host | `setVoiceCallMenuRects` | name | static | rects, … |
| Page → host | `setVoiceCallPreviewHold` | name | static | held, … |
| Page → host | `setVoiceCallPreviewHost` | name | static | available, … |
| Page → host | `setVoiceCaptionsPreference` | name | static | enabled, … |
| Page → host | `setVoiceEntryVariant` | name | static | override, … |
| Page → host | `startDictation` | — | static | composerId, requestId |
| Page → host | `startVoiceCall` | name | static | threadId, embodimentEnabled, … |
| Page → host | `stopDictation` | name | static | trigger, … |
| Page → host | `ttsRequest` | name | static | id, voiceId, text |
| Page → host | `unregisterDictationComposer` | name | static | composerId |
| Page → host | `voiceCallButtonShown` | name | static | threadId, placement, educationLabel, pageGeneration, … |
| Page → host | `voiceCallPreviewAdmitted` | name | static | … |
| Page → host | `voiceCallPreviewReplaced` | name | static | … |
| Page → host | `webVoiceCallCaptions` | — | static | … |
| Page → host | `webVoiceCallHungUp` | — | static | — |
| Page → host | `webVoiceCallOffered` | — | static | … |
| Page → host | `webVoiceCallStartResult` | — | static | source, accepted |
| Page → host | `webVoiceCallState` | — | static | live, status, muted, speakerMuted, agentSpeaking, … |

### Files and connectors

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `connectorConnected` | name | callable | — |
| Host → page | `connectorsChanged` | name | callable | 0 args |
| Host → page | `provideCalendarEvent` | name | callable | — |
| Host → page | `provideConnectorPermissionDefault` | name | callable | — |
| Host → page | `provideFileSystemAppAccess` | name | callable | — |
| Host → page | `provideHatchEmail` | name | callable | — |
| Host → page | `provideLocationFix` | name | callable | — |
| Host → page | `setFileSystemAccessSettings` | name | callable | — |
| Host → page | `setLocalConnectors` | direct | callable | 1 arg |
| Host → page | `userLocationFix` | — | callable | — |
| Page → host | `addBlockedFolder` | name | static | — |
| Page → host | `calendarEventDetails` | name | static | id, itemId, externalId, startTime |
| Page → host | `discoverChromeProfiles` | name | static | — |
| Page → host | `filePreviewEvent` | name | static | … |
| Page → host | `localUserMessageSubmitted` | name | static | id, generation, deadlineUnixMs, cancellationGeneration, startedAt |
| Page → host | `openFile` | name | static | path |
| Page → host | `openLocalConnectorSettings` | name | static | id, path, settingsTab |
| Page → host | `refreshLocalConnectors` | name | static | — |
| Page → host | `removeBlockedFolder` | name | static | — |
| Page → host | `requestFileSystemAccessPermission` | name | static | permission, expectedAction, path |
| Page → host | `requestLocalConnectorPermission` | name | static | id, permissionId, expectedAction, path, … |
| Page → host | `restartToConnectLocalConnector` | name | static | id, path, … |
| Page → host | `saveFile` | name | static | filename, mimeType, dataBase64 |
| Page → host | `setConnectorPermissionDefault` | name | static | id, policy, … |
| Page → host | `setContainedFileChanges` | — | static | enabled |
| Page → host | `setFileSystemAppAccess` | name | static | requestId, id, mode |
| Page → host | `setFileSystemPhotoAccess` | name | static | enabled |
| Page → host | `setGeolocationSources` | name | static | sources |
| Page → host | `setLocalConnectorAutoSync` | name | static | id, enabled |
| Page → host | `setLocalConnectorEnabled` | name | static | id, enabled |
| Page → host | `setLocalConnectorHitlMode` | name | static | id, access, mode |
| Page → host | `setUserLocationWatch` | name | static | active |
| Page → host | `shareFile` | name | static | mimeType, dataBase64, … |

### Browser and control

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `invokeUiControl` | direct | callable | — |
| Host → page | `provideLinkedBrowserPreview` | name | callable | — |
| Host → page | `provideLinkedBrowserTaskRequest` | name | callable | — |
| Host → page | `provideLinkedBrowserTaskShown` | name | callable | — |
| Host → page | `provideLockedComputerUse` | name | callable | — |
| Host → page | `scriptAccessActivityChanged` | — | callable | — |
| Host → page | `setBlockedAppsSettings` | direct | callable | — |
| Host → page | `setBrowserClipboardAppLifecycle` | name | callable | — |
| Host → page | `setBrowserExtension` | name | callable | — |
| Host → page | `setComputerControlGeneration` | direct | callable | — |
| Host → page | `setCuaSettings` | direct | callable | 1 arg |
| Host → page | `setLinkedBrowser` | name | callable | — |
| Host → page | `setScriptAccessActivity` | — | callable | — |
| Host → page | `setScriptAccessSettings` | — | callable | — |
| Host → page | `setSettingsUiControl` | name | callable | — |
| Host → page | `setSystemPermissions` | name | callable | — |
| Host → page | `setTrustedPasteAvailable` | name | callable | — |
| Host → page | `trustedPasteResult` | name | callable | — |
| Page → host | `addBlockedApp` | — | static | — |
| Page → host | `addScriptAccessFolder` | name | static | — |
| Page → host | `chooseChromeFolder` | name | static | — |
| Page → host | `chromeExtensionUpsellAutoShown` | name | static | — |
| Page → host | `clearScriptAccessActivity` | name | static | — |
| Page → host | `computerUseActivityEnded` | name | static | agentId |
| Page → host | `linkedBrowserInput` | name | static | browserTaskId, event |
| Page → host | `linkedBrowserPreview` | name | static | browserTaskId, watch, targetId, maxWidth, maxHeight |
| Page → host | `linkedBrowserTaskRequest` | name | static | id, method, params |
| Page → host | `linkedBrowserTaskShow` | name | static | id, browserTaskId, targetId, … |
| Page → host | `linkedBrowserViewer` | name | static | browserTaskId, viewer |
| Page → host | `loadScriptAccessActivity` | name | static | — |
| Page → host | `openChromeExtensionDetails` | name | static | — |
| Page → host | `openChromeExtensionInstall` | name | static | — |
| Page → host | `openCuaSystemSettings` | name | static | permissionId, path |
| Page → host | `openScriptAccessFolder` | name | static | … |
| Page → host | `openShortcutPermissions` | name | static | — |
| Page → host | `openSystemPermissionSettings` | name | static | permission |
| Page → host | `performTrustedPaste` | name | static | — |
| Page → host | `removeBlockedApp` | name | static | — |
| Page → host | `removeScriptAccessFolder` | name | static | path |
| Page → host | `removeScriptAccessRepository` | name | static | name |
| Page → host | `resetScriptAccess` | name | static | — |
| Page → host | `restartForCuaPermission` | name | static | permissionId, path |
| Page → host | `retryLockedComputerUseDisarm` | name | static | — |
| Page → host | `revealScriptAccessRepository` | name | static | name |
| Page → host | `setCuaKeepScreenAwake` | name | static | enabled |
| Page → host | `setCuaPermissionPolicy` | name | static | id, policy |
| Page → host | `setLocalBrowserEnabled` | name | static | enabled |
| Page → host | `setLockedComputerUse` | name | static | — |
| Page → host | `setScriptAccessValue` | name | static | row, value |
| Page → host | `settingsUiControlChanged` | name | static | settings |
| Page → host | `startChromeImport` | name | static | profileId, categories, quitChrome |
| Page → host | `uiControlCommands` | name | static | commands |
| Page → host | `uiControlInvokeResult` | name | static | id, result |

### Windows and preferences

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `noteUserActivity` | name | callable | 0 args |
| Host → page | `openSettingsTab` | name | invoked | 2 args |
| Host → page | `setAppBehaviorSettings` | direct | callable | — |
| Host → page | `setAttention` | direct | callable | 1 arg |
| Host → page | `setEngagement` | direct | callable | 1 arg |
| Host → page | `setPresence` | direct | callable | 1 arg |
| Host → page | `setSettingsTheme` | name | callable | — |
| Host → page | `setShortcutSettings` | direct | callable | 1 arg |
| Host → page | `setTheme` | direct | invoked | 2 args |
| Host → page | `setTimeSpentEligible` | name | callable | 1 arg |
| Host → page | `setUpdateStatus` | direct | callable | 1 arg |
| Page → host | `chatThemeChanged` | name | emitted | userBubble |
| Page → host | `checkForUpdates` | name | static | — |
| Page → host | `installUpdate` | — | static | — |
| Page → host | `openSettingsWindow` | name | static | destination |
| Page → host | `refreshAppBehaviorSettings` | name | static | — |
| Page → host | `setDurableCache` | — | static | name, value |
| Page → host | `setDurablePreference` | name | static | key, value |
| Page → host | `setKeepAwake` | name | static | enabled |
| Page → host | `setKeyboardShortcut` | name | static | id, value |
| Page → host | `setNotificationsEnabled` | name | static | enabled |
| Page → host | `setRunOnStartup` | — | static | enabled |
| Page → host | `setShowFloatingButton` | name | static | enabled |
| Page → host | `setShowMenuBarItem` | name | static | enabled |
| Page → host | `settingsThemeChanged` | name | emitted | theme |
| Page → host | `themeChanged` | — | emitted | isDark, preference |
| Page → host | `unreadBadge` | — | emitted | count |
| Page → host | `windowDragRegions` | name | emitted | rects |

### Chat and work

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `cancelChatTurn` | name | callable | 4 args |
| Host → page | `getUnsentWork` | name | callable | 0 args |
| Host → page | `hideApproval` | name | callable | 1 arg |
| Host → page | `onSpaceViewEvent` | name | callable | — |
| Host → page | `provideChatTurnStarted` | name | callable | — |
| Host → page | `provideLocalUserSubmission` | name | callable | — |
| Host → page | `refreshChatHistory` | direct | callable | 1 arg |
| Host → page | `restoreComposerText` | name | invoked | 2 args |
| Host → page | `send` | direct | callable | 5 args |
| Host → page | `setComposerInset` | direct | invoked | 1 arg |
| Host → page | `setModelLockSimulated` | name | callable | 1 arg |
| Host → page | `showApproval` | name | callable | 1 arg |
| Host → page | `warmUpChat` | name | callable | 1 arg |
| Page → host | `agentStatus` | name | static | agentId, activityCode, activityText, activityEmoji, subagentCount |
| Page → host | `approvalStatus` | name | emitted | hasPendingApproval, approvalIds, sharedApprovalIds |
| Page → host | `approvalSurfaceReady` | name | static | ready |
| Page → host | `cancelLocalUserSubmission` | name | static | id, generation, permit |
| Page → host | `chatTurnStarted` | name | static | id, startedAt, expiresAt, … |
| Page → host | `chatTurnStopped` | — | static | — |
| Page → host | `clearReplyContext` | name | emitted | — |
| Page → host | `confirmLocalUserSubmission` | name | static | id, generation, permit, … |
| Page → host | `modelLockState` | — | emitted | — |
| Page → host | `sendResult` | name | static | ok, reason, sendId |
| Page → host | `setReplyContext` | — | static | messageId, previewText |
| Page → host | `spaceViewCommand` | name | static | stageId, command, … |
| Page → host | `spaceViewports` | — | static | stages |
| Page → host | `turnFinished` | — | static | payload |

### Onboarding and support

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `cancelBugReportLogs` | name | callable | — |
| Host → page | `collectBugReportLogs` | direct | callable | — |
| Host → page | `provideHelpTicketResult` | name | callable | 2 args |
| Host → page | `provideInviteReveal` | name | callable | — |
| Host → page | `setMetaConfig` | direct | callable | 1 arg |
| Page → host | `bugReportLogsResult` | name | static | id, result |
| Page → host | `debugLog` | name | emitted | message |
| Page → host | `logMetaConfigExposure` | name | static | loggingIds |
| Page → host | `onboardingEvent` | — | emitted | eventName, metadata |
| Page → host | `openBugReport` | — | static | — |
| Page → host | `requestInviteReveal` | name | static | id, code, mark, subscriptionViewerKey |
| Page → host | `restartOnboarding` | name | static | — |
| Page → host | `setMetaConfigOverrides` | name | static | overrides |
| Page → host | `submitHelpTicket` | name | static | id, … |
| Page → host | `telemetryBatch` | name | static | batch |
| Page → host | `triggerTestCrash` | name | static | — |

### Other

| Direction | Name | Native | Offline | Shape hint |
|---|---|---|---|---|
| Host → page | `clearQuotedMessage` | direct | callable | 0 args |
| Host → page | `init` | direct | invoked | 1 arg |
| Host → page | `nameRequirementChanged` | name | callable | — |
| Host → page | `noteMacOpen` | — | callable | 5 args |
| Host → page | `noteMacOpenLeft` | — | callable | 2 args |
| Host → page | `onHardwareVolumeKey` | name | callable | — |
| Host → page | `provideLanguagePreference` | name | callable | — |
| Host → page | `provideNameRequirement` | name | callable | — |
| Host → page | `provideViewerNameSave` | name | callable | — |
| Host → page | `setDaemonCapabilities` | name | callable | — |
| Page → host | `bootSkeletonVisible` | name | emitted | visible, generation |
| Page → host | `embedRootFailed` | — | static | — |
| Page → host | `openLink` | name | static | url |
| Page → host | `ready` | name | emitted | generation |
| Page → host | `requestNameRequirement` | name | static | id, … |
| Page → host | `resetHatch` | name | static | origin |
| Page → host | `saveViewerName` | — | static | id, firstName, lastName, subscriptionViewerKey |
| Page → host | `setFullDiskAccessEnabled` | name | static | enabled, path |
| Page → host | `setLanguagePreference` | name | static | id, locale |

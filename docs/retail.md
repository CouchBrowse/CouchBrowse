# Retail Xbox validation plan

**Proposed only.** No account, reservation, submission, installation or public launch has been attempted. Start only after separate authorization and resolution of [the decision gates](phase-0.md). The current unsigned fixture probe is a build check, not an installable Store candidate.

## Controlled distribution

1. Confirm eligibility for an Xbox browser, the test vehicle, privacy terms, dependency rights and the real publisher. Register the appropriate [verified developer account](https://learn.microsoft.com/en-us/windows/apps/publish/partner-center/open-a-developer-account) and reserve the name only when authorized. A non-game UWP app follows the app path. The [Xbox FAQ](https://learn.microsoft.com/en-us/windows/uwp/xbox-apps/frequently-asked-questions) describes additional Xbox review and the inability to connect Visual Studio in Retail Mode.
2. Prepare a compliant, useful test submission with the assigned package identity, publisher, version, Store assets and notices. Replace the placeholders. Produce a Release x64 [.msixupload or .appxupload](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements) using Store tooling in a trusted build, with the fourth version component zero. Keep private credentials outside PR jobs. Validate dependencies, restricted capabilities, age rating, markets, support contact, privacy URL, screenshots, content rights and safety claims. Run Windows App Certification Kit. Include precise controller steps, fixtures, known limits and download denial in certification notes.
3. On [Packages](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/upload-app-packages) explicitly enable **Windows 10 Xbox** for Windows.Universal. It is off by default. Select only tested families. The non-game path requires neutral or x64 built with SDK 14393 or later. Use x64 with SDK 22621 and verify applicability of the highest eligible version and minimum OS on every target.
4. Set Free and [Private audience](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/visibility-options) on the **first** submission. Use a known user group of testers’ personal Microsoft accounts. Leave automatic transition to public unchecked. A hidden public listing is insufficient. Use the authenticated private listing link. Microsoft explicitly names Xbox One. Confirm Series S/X availability independently.
5. Only with submission authorization, request [Store certification](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-certification-process). Expect security, technical, content and Xbox review. Resolve failures before relying on Store delivery. Once privately published, test sign-in, acquisition and updates via the normal Store in Retail Mode. No debugger, sideload, Developer Mode or separate CouchBrowse login. Confirm a nonmember cannot acquire the listing. Removing testers can leave existing installs usable.
6. Public availability requires another explicit decision and potentially another certification. Public cannot be reverted to private on the same product. Plan to halt acquisition and issue a higher-version Store fix if necessary. Private approval does not establish public acceptance.

## Hardware matrix

Each cell needs a dated observation. Record console variant, OS build, app version and Git SHA, actual WebView2 runtime, controller type, display mode and pass/fail with minimal redacted notes. Never record account identifiers, cookies, browsing history or tokens.

| Retail model | Acquire, launch, update | Controls and Quick Return | Media and fullscreen | Safety, memory and resume |
| --- | --- | --- | --- | --- |
| Original Xbox One | Untested | Untested | Untested | Untested |
| Xbox One S / One X | Untested | Untested | Untested | Untested |
| Xbox Series S | Untested | Untested | Untested | Untested |
| Xbox Series X | Untested | Untested | Untested | Untested |

### Exercise the current probe in a future approved test build

- Start cold and select **Start local tests** after reading the notice. Record any initialization HRESULT, displayed runtime, memory usage and limit. Verify the top video and both embedded videos decode the moving pattern. The two frames use distinct [virtual host mappings](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/working-with-local-content). Media loading can be slow with this mapping. Loading alone is insufficient.
- Use **Play / pause**, then X, and observe actual frame progression. Use **Fullscreen** and repeat X, Y and the shoulders with the page focused. Check the shortcut and fullscreen counters after exit. Verify focus returns and no unintended page actions occur. Try both embedded players with their own controls. X targets only the top fixture.
- Select **Pop-up** then **Three pop-ups**. Record delivered event counts and the blocked counter. No external or unexpected foreground window should appear. Browser suppression can reduce event counts. Start playback and select **Approved child**. Expect one managed secondary. Cycle LB/RB, tap Y on the child, and check the original view, visible focus and playback continuity. Tap Y again on the stream. It must survive. Repeat with a hold of at least 650 ms. No second close on release.
- Select **Blocked redirect**. The page must stay put. Select **Committed detour** and tap Y to reload the known fixture even after location.replace. Record loss of playback or focus separately. Stress repeated open/close, controller reconnect and Guide/suspend during Y. Record missed or doubled input and recovery latency.
- Select **Request test**. Require the native filter count and the synthetic 403. Network failure alone is inconclusive. Select **Download test**. Require cancellation, a counter increment, no save UI and no user-accessible file. No Internet capability is declared. Third-party network behavior is outside this test.
- Record memory at idle, during playback, with a second view, after repeated closes and on return from a game. Watch for process failure, audio continuing after close, crashes or monotonic growth. The displayed MemoryManager snapshot may exclude costs. Confirm actual budget and suspension behavior on hardware.

### Additional gates before any product claim

A later authorized build must test intentional new windows, nested and sibling chains, pending callbacks, focus restoration within players, address entry, site exceptions, same-document and server redirects, Menu/View and stick routing. Use controlled HTTPS origins with rights-cleared test streams. Test direct H.264/AAC, HLS and DASH separately with native and MSE paths, then codec, cross-origin iframe, autoplay, seek, captions, fullscreen, suspend and low-memory cases. Respect denied playback and access controls. Test standard browser download surfaces, permissions, origin display, family settings, storage separation on user change and failed certificate handling. Compare unwanted-window counts and Y recovery time against stock Edge on the same controlled pages. No superiority claim until measured.

Stop on unavailable or stale runtime, unsafe navigation or file exposure, mandatory diagnostics incompatible with requirements, unresolved redistribution rights, unreliable recovery or failed Store eligibility. Reassess per device before expanding scope.

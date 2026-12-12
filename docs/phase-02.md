# Phase 0.2 · Restricted Series X playback test

**NO-GO for private Store submission.** This candidate is ready for technical review. Private distribution still depends on approval of the bounded product purpose, AGPL and dependency clearance, completed publisher identity, and evidence from execution and certification. The maintainer approved limited Microsoft platform processing and authorized implementation of this candidate.

## Candidate and build

Packaged silent video uses the existing generated FFmpeg test pattern. Native controls provide visible system focus, packaged playback, fullscreen layout, a deliberate secondary, a burst of blocked new-window requests, a detour, position sampling, retry, end session and a privacy/source screen. A selects focused controls. The directional pad moves focus. X plays or pauses. B exits fullscreen or closes the notice, then recovers the stream if applicable. Y returns on a short press and clears the secondary when observed held for at least 650 ms. LB/RB cycle the two views. The fullscreen layout fills the app window and retains a native Exit fullscreen button. It does not rely on HTML fullscreen or gamepad events inside an iframe.

A normal tab return keeps the same WebView2 instance. A committed detour needs a reload and can lose position. Secondaries take the same process budget and are discarded on reported high memory pressure. Initialization is serialized. A failed step reports its stage and HRESULT and offers retry. Browser profile data is cleared before a new run, and the UWP application keeps the platform's default single-user model. Actual Series X user switching, controller routing and resource use remain separate checks. [Microsoft Xbox single-user guidance](https://learn.microsoft.com/en-us/previous-versions/windows/uwp/xbox-apps/multi-user-applications)

The default build packages only the candidate pages under `src/Probe/Playback/` and the original clip. The intentional blob download and other negative fixtures stay in the development harness. On a local Windows checkout, build the candidate with `./build.ps1`. To build the harness use `./build.ps1 -DevelopmentHarness`. Test the blob fixture using its web control and expect cancellation with no successful save. The native cancellation handlers are shared. The harness is a development diagnostic. Scope and settings differ from the candidate.

The [CI jobs](https://github.com/CouchBrowse/CouchBrowse/pull/1/checks) report portable tests, static payload assertions and unsigned x64 package validation separately from the attempted UWP install, UI Automation smoke and WACK. The Windows validation step creates a temporary signing certificate on the test runner, uses it for local installation and removes it afterwards. There are no persisted binaries or signing secrets in GitHub. A green packaging job can coexist with a failed or unsupported runtime validation step. Consult the detailed step log and final PR report for the result at the exact commit.

## Series X acceptance

Use the [existing Partner Center checklist](series-x.md) and [Store listing drafts](../store/README.md), after clearance and authorization. Sign in with the invited personal Microsoft account on the retail console. Record the OS version, package version, Git SHA, local WebView2 version, display and controller type. Keep results local or manually share a redacted summary. Exclude account names, device IDs and crash files.

| Run | Accept when |
| --- | --- |
| Acquire and launch | The authenticated private Store listing installs in Retail Mode and the initial notice is legible and reachable using A, directional controls and B. Start reports the actual runtime. An induced local Windows startup failure supports retry. |
| Playback and navigation | A selects exactly once. X toggles playback. Check position advances while playing and stays fixed when paused. Main, same-origin and cross-origin players display the moving clip. B exits fullscreen with visible focus and does not accidentally navigate the console. |
| Short and held Y | Record position, open a secondary, use LB/RB, then tap Y. The previous player stays alive and the active view returns to it. Hold Y beyond 650 ms and confirm one cleanup action without a trailing close. Test fullscreen and reconnect during a Y press. |
| Controlled navigation | Repeat Block pop-ups and verify blocked requests or browser suppression and no new window. Repeat Try a detour and recover with Y or B. A reload can restart the clip. Open a secondary twice quickly and confirm at most two live views. |
| Resource behavior | Record local memory at start, during fullscreen, with the secondary active and over repeated recovery. Test Guide, suspend, resume, controller reconnect and memory pressure without a debugger. A disposed secondary cannot return after recovery. |
| User separation | With two authorized test accounts, switch Xbox users and relaunch where prompted. Verify the platform associates each launch with its owner and counters, navigation, playback and prior state do not leak. Return to the first account and repeat. If only one invited account is available, record the limitation and try the private acquisition denial using an existing nonmember. |
| Containment | Check the candidate for Save As, standard file export shortcuts, context menus, external navigation and unexpected UI. In the development harness verify the intentional blob request is cancelled. Confirm local counters and notice report only supported behavior. |

Only expand to Series S and Xbox One after reviewing these results. No Internet browsing, HLS/DASH, commercial DRM or production filtering claims follow from the local run.

## Outstanding decisions

1. Verify the publisher's account and exact Store package identity, name, market, privacy contact and health of hosted privacy and source links. Do not substitute the local probe identity.
2. Use the [single Microsoft inquiry](support-inquiry.md) for private certification scope, browser eligibility and servicing, privacy controls, policy interpretation and actual agreement text. The current official v8.11 link redirects to a host returning HTTP 403. See the [focused license follow-up](licensing.md#phase-02-v811-follow-up).
3. Clear the AGPL, Microsoft dependencies and Store customer terms. Complete the listing and obtain representative assets. Confirm private scope, run any missed Windows smoke and WACK checks in a supported Windows session, then seek separate authorization for certification and private publication. The Series X install itself remains unverified.

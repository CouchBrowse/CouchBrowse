# CouchBrowse · Phase 0 review

Evidence reviewed 12 December 2026. This decision covers public Microsoft Store delivery to Xbox One, Series S and Series X in Retail Mode.

**NO-GO for a production browser.** There is a credible Xbox WebView2 integration to investigate. No candidate has demonstrated all the requirements. The strongest conflict is required Microsoft runtime diagnostics versus a literal ban on telemetry. Retail runtime currency, dependable controller recovery, download containment, licensing and Store acceptance remain independent gates. Do not proceed to open-web development, distribution or a Store submission at this checkpoint.

## What the evidence establishes

| Evidence | Scope |
| --- | --- |
| Published platform documentation | WebView2 names Xbox. The WinUI 2 tutorial names C# UWP and Xbox. Neither promises specific runtime versions or every API on each console. |
| Automated model | The same C# sources build for .NET 10 tests and the UWP host. Thirteen test groups cover recovery, limits and input edges, including 10,000 seeded operations. |
| Desktop fixture check | Linux Chromium 156.0.8078.79 via Playwright played the top-level, same-origin and second-origin videos, toggled pause and fullscreen, opened one plus three windows and a child, and followed both replacements. This checks stimulus generation only. |
| Windows build | See the exact commit and job results in the [draft review](https://github.com/CouchBrowse/CouchBrowse/pull/1). The Windows job builds and inspects an unsigned x64 MSIX. It does not launch the app. |
| Retail hardware and certification | No installation, controller test, playback measurement, Store ingestion or certification on any model. |

### Engine decision

The [Xbox application architecture page](https://learn.microsoft.com/en-us/windows/uwp/apps-for-xbox/application-architecture) dated 2022-10-24 says WebView2 is “not yet supported” and discusses the older WebView. The [WinUI 2 tutorial](https://learn.microsoft.com/en-us/microsoft-edge/webview2/get-started/winui2) dated 2025-02-04 explicitly applies to Windows and Xbox. The [engine team's overview](https://learn.microsoft.com/en-us/microsoft-edge/webview2/) dated 2026-10-02 lists Xbox as a supported device. Give the newer, product-specific statements more weight. Microsoft's [Xbox media samples](https://github.com/microsoft/Media-App-Samples-for-XBOX) reinforce this direction, but their testing notes cover Windows and their console deployment uses Developer Mode.

Use a small **C# UWP x64 host with WinUI 2 and system WebView2** to measure the gap. WinUI 2 exposes CoreWebView2 but hides the native controller. [UWP limitations](https://learn.microsoft.com/en-us/microsoft-edge/webview2/platforms/winui2-uwp) include unavailable environment and controller options. [SDK 1.0.4370.26](https://learn.microsoft.com/en-us/microsoft-edge/webview2/release-notes/sdk/) targets Runtime 158. The SDK package is a binding. Measure the actual runtime, servicing cadence, feature availability and initialization failure on retail consoles. Desktop [Evergreen and Fixed Version](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/evergreen-vs-fixed-version) install options establish no right or ability to install a separate runtime on Xbox.

| Alternative | Reason to exclude at this checkpoint |
| --- | --- |
| [Legacy UWP WebView](https://learn.microsoft.com/en-us/uwp/api/windows.ui.xaml.controls.webview) | EdgeHTML's Store exception is for existing browsers. CouchBrowse is new. |
| Own Chromium or Gecko port, including desktop wrappers | Policy permits the engine families. No supported retail UWP port, sandbox, patch pipeline and resource fit established. A desktop EXE, WinUI 3 or PC WebView2 demo cannot substitute for an Xbox deployment path. |
| Native UWP MediaPlayer, external Edge or hosted web app | Native playback cannot host arbitrary site UI. External Edge gives up tab control. A site wrapper does not supply general browser policy controls and Store policy requires the web app publisher to own the domain. |

If WebView2 fails a mandatory gate, stop. Do not fall back to EdgeHTML, a remote proxy, sideloading, private APIs or weakened browser protections.

## Store eligibility

[Microsoft Store Policies v7.20](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies) specifically address console browsers. This is conditional eligibility, without preapproval.

- **10.2.1** requires Chromium or Gecko within two major versions of upstream, faster fixes for known security issues and consistent site compatibility, including licensability of proprietary compatibility components. WebView2 uses Edge Chromium. Confirm Microsoft accepts its Xbox servicing model and compare actual versions to upstream over time. Block release if freshness or patch timing is unverifiable. Test filter exceptions and ordinary compatibility with filtering disabled.
- **10.2.1 and 10.13.4** prohibit offering file download or copy beyond what the app needs, general OS, filesystem or attached-media browsing, and requesting or storing Microsoft account usernames or passwords. Disallow Save As, download UI, open-in-app escape routes, exports, credential storage and file access. Clarify third-party Microsoft login flows and verify site isolation with Store review. A cancelled download event alone cannot prove compliance.
- **10.2.5 and 10.2.9** require Store packaging and servicing for Xbox. Direct installer URLs are PC-only. **10.1, 10.3 and 10.4** require genuine value, accurate claims, a testable submission and usable, stable operation. A fixture-only utility may fail even private review. Never submit this build as a working browser.
- **10.5, 10.6, 11.2 and 11.11** require privacy disclosures, justified capabilities, content rights and accurate ratings. Resolve 11.11.3 opt-in for higher-rated web content through compliant content controls without a mandatory account. Validate family controls and applicable content/UGC rules. Do not claim unrestricted compatibility or promote unauthorized streaming.
- **10.14** requires a company account for an organization, trade or business, including names reasonably perceived as businesses. Verify legal status and authorization for WiZ3RD Libre. GitHub organization ownership establishes neither. [New Store onboarding](https://learn.microsoft.com/en-us/windows/apps/publish/partner-center/open-a-developer-account) describes free initial registration via storedeveloper.microsoft.com for both account types. Confirm regional eligibility, identity/business checks and support details. Legacy paths may differ. No account or paid service was created.

See the [distribution and test protocol](retail.md) for Xbox targeting, private acquisition, public release gates and rollback limits.

## Architecture and failure boundaries

The controller adapter emits commands. The UI thread owns one portable tab graph. Each entry has a stable numeric ID, with a live opener for every non-root tab. The platform adapter owns WebView2 controls by ID. No page can choose IDs or issue native commands.

1. The protected stream survives close, navigation and purge. A short Y acts on release, avoiding a double action on hold. It closes the visible child and focuses its nearest live opener. Closing a parent splices descendants to that parent’s opener. Order only controls LB/RB. A 650 ms hold removes secondaries, retains deliberate tabs and focuses the stream. Stale opens and over-cap requests fail. Ad detection is unnecessary.
2. Keep a live stream view when switching. Request native focus and avoid navigating it. The page, OS or web process may still pause, lose DOM focus or discard playback. The probe measures this with a two-view ceiling. No crash restoration guarantee.
3. Prefer cancelling unwanted navigation before commit. After a committed detour, Y requests the last host-approved HTTPS GET checkpoint. The fixture uses a fixed URL. Reload can lose position, live tokens, POST state, frame state and DRM sessions. Future hosts must require explicit approval for new checkpoints, avoid replay of non-idempotent requests, bound recovery to one attempt per action and offer manual recovery on loops. Never persist signed URLs or rely on a single history Back.
4. Future site permissions belong in trusted native controls with a persistent real origin display. Key local, revocable exceptions by canonical scheme, host and port, separately for requests, redirects and pop-ups. Default deny unexpected windows, offer explicit open-once or intentional tab creation, and revoke on user switch. An exception cannot relax TLS, isolation, download or platform protections. No arbitrary address entry or exceptions ship in this probe.

### What the adapter tests

Read the [WinRT event reference](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2) alongside [WebView2 security guidance](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security). These are API contracts. Measure availability and behavior separately on each Xbox.

| Surface | Probe and remaining risk |
| --- | --- |
| [NewWindowRequested](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2newwindowrequestedeventargs) | Mark handled immediately. Only the exact user-initiated child fixture can open an isolated secondary. The Edge pop-up blocker is disabled for WebView. A gesture alone can be deceptive. Real opener-dependent flows need deferral, same environment/profile and validated NewWindow assignment. WinUI may constrain this. |
| [NavigationStarting](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2navigationstartingeventargs) | Exact top-level fixture allowlist. Cancellation can race GET traffic. Track [redirect chains](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/navigation-events) by navigation ID in a future adapter, plus SourceChanged, HistoryChanged and frame events for script and same-document changes. Test replacement, HTTP 3xx, hash, pushState and loops separately. |
| WebResourceRequested | Three-argument filter with all supported source kinds and a synthetic 403 for filter.invalid. Verify frame/worker coverage, cache and latency before designing rules. A response notification is too late to block. First-party and server-stitched video ads may be indistinguishable. Keep Quick Return independent. |
| Downloads and permissions | Cancel DownloadStarting and external schemes, deny permissions, turn off host objects, web messaging, developer tools, context menus, browser accelerators, password saving and autofill. Preserve SmartScreen, TLS validation, sandbox, CORS, CSP and same-origin policy. Test PDF, blob, data, attachment, save shortcuts and file pickers before public browsing. |
| Fullscreen and media | ContainsFullScreenElementChanged hides the report. X invokes a fixed action on the trusted top-level fixture only. [Frames](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/frames) can use different origins, policies and activation requirements. Never assume parent DOM access, bypass player controls or expose a host bridge. Use ordinary player interaction when shortcuts are unsupported. |

### Remote control and resource budget

[Gamepad readings](https://learn.microsoft.com/en-us/windows/uwp/gaming/gamepad-and-vibration) and [XAML focus and mouse mode](https://learn.microsoft.com/en-us/windows/uwp/ui-input/gamepad-and-remote-interactions) are distinct. The host samples the first pad every 20 ms on the UI dispatcher. It handles X, Y and shoulders, resets across input changes, and waits for neutral. Polling cannot guarantee delivery, suppress duplicate webpage input, or survive a stalled UI thread. Measure missed taps and fullscreen behavior. Test multiple users and controllers before selecting a production ownership model.

| Proposed defaults | Status |
| --- | --- |
| A select, B back, Menu controls, View mode | Modeled as edges. Native and web routing, system back, reserved keys and duplicate actions need testing. |
| X play/pause, Y return, hold Y purge, LB/RB cycle | Wired in probe. A held Y has no trailing close. Focus change cancels a pending press. |
| Left cursor, right scroll | Evaluate Xbox pointer mode, thumbstick dead zones and acceleration with both XAML and web focus. No synthetic OS-wide input. |

Later keep remapping local, reject collisions, retain a reachable recovery command and offer reset. Evaluate a configurable hold threshold and optional immediate-on-press mode with hold disabled. Preserve system shortcuts. No settings UI yet.

[Archived Xbox resource guidance](https://learn.microsoft.com/en-us/previous-versions/windows/uwp/xbox-apps/system-resource-allocation) lists x64, 1 GB foreground, 128 MB for applicable concurrent background apps, shared 2–4 CPU cores and a share of 45% GPU. Debugging can remove memory limits. [4K guidance](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/hevc-xbox) describes 3.25 GB with restricted hevcPlayback, 2 GB above baseline, implying a different baseline. Do not assume either figure is the live ceiling. Budget conservatively against 1 GB, measure MemoryManager limits, and account for graphics and web processes. Do not request the flag. It changes game concurrency and suspension. On pressure refuse new views first, release disposable children, and expect cold recovery after termination.

[Supported Xbox technologies](https://learn.microsoft.com/en-us/windows/uwp/apps-for-xbox/supported-technologies) list DASH (preferred), HLS and MSE via WebView. H.264 up to 1080p60 is listed across consoles, HEVC up to 4K60 excludes original One, and VP9 4K60 is listed for One X and Series S/X. See also the [Xbox codec table](https://learn.microsoft.com/en-us/windows/apps/develop/media-authoring-processing/supported-codecs). These device capabilities cannot establish HTML media, native manifest, MSE player, frame, audio or hardware decode support in WebView2. The Xbox page lists PlayReady only. Never promise Widevine, FairPlay or protected playback. Respect origin restrictions, DRM, paywalls and service terms.

## Licensing and privacy

- Preserve [AGPL v3](../LICENSE). For any distribution review corresponding source, build instructions, notices, downstream rights, further restrictions and installation information where applicable (§§1, 4–7, 10). Review §13 for modified network-interactive versions. Assess Store terms and console signing constraints with counsel. No assumption that a dependency is a System Library or that public source alone solves distribution.
- The [WebView2 SDK NuGet](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4370.26) LICENSE.txt contains BSD-style three-clause terms. Preserve the notice and disclaimer in binary materials. The system Edge runtime is separate. [WinUI 2.8.7](https://www.nuget.org/packages/Microsoft.UI.Xaml/2.8.7) ships Microsoft terms in license.txt §2, including downstream conditions and copyleft-sensitive restrictions. [UWP 6.2.14 terms](https://github.com/microsoft/dotnet/blob/master/releases/UWP/LICENSE.TXT) §3 also restrict redistribution. Development/testing permission does not clear combined AGPL redistribution. Inventory actual packaged components, frameworks, transitive native code and codec rights before any distribution, including private beta. Obtain compatible terms or stop.
- No list or blocker library bundled. [EasyList’s license statement](https://github.com/easylist/easylist.github.io/blob/f10a5d3773c95864280e2c1d832b30e681031595/content/pages/COPYING.rst) offers GPL-3.0-or-later or CC BY-SA 3.0-or-later unless excepted. Prefer the GPLv3 option for reviewed data, retain source, attribution, changes and license, and assess §13 combination rules. Externally referenced lists can differ. Verify every input separately, pin hashes and use bounded declarative rules without executable updates. A locally maintained small original list is simpler. No subscription server required.
- [WebView2 data and privacy](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/data-privacy) describes required diagnostics even with optional diagnostics off, crash reporting, SmartScreen and a user notice requirement. Windows controls may differ on Xbox. CouchBrowse adds no collection. The probe displays notice before initialization. Do not disable protective features. Under the strict no-telemetry requirement, require affirmative evidence of a compliant platform path or retain NO-GO.

## Next decision

If separately authorized, first seek Microsoft clarification on runtime diagnostics, Xbox browser acceptance, patch cadence and private review, plus a distribution license review. Only after those gates clear should a Store-associated test candidate and physical verification be considered. If they cannot clear, stop. No release, service purchase, visibility change, merge or Store operation is part of Phase 0.

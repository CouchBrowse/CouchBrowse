# Phase 0.1 · Private testing readiness

**12 December 2026 · GO for bounded candidate development after authorization. NO-GO for submission, private distribution, open browsing or public release.** A useful controller and playback test can be developed and checked without conveying a binary, enabling real-site filtering or assuming privacy approval. The current probe is not ready for certification. Stop at this review.

| Decision record | Purpose |
| --- | --- |
| [Privacy proposal and draft notice](privacy-proposal.md) | Maintainer decision, optional diagnostics and remaining disclosures |
| [Redistribution review](licensing.md) | Actual MSIX inventory, copyleft options, Microsoft dependencies and filters |
| [Series X checklist](series-x.md) | Exact Partner Center fields, assets, certification and first hardware run |
| [Consolidated inquiry](support-inquiry.md) | Official support routes and unsent question set |
| [Phase 0 investigation](phase-0.md) | Original platform, media and architecture evidence at the baseline |

## Disposition of Phase 0 blockers

| Gate | Status and evidence needed |
| --- | --- |
| Zero telemetry | **Blocked under the current rule.** The proposed exception addresses required platform diagnostics if approved and accurately scoped. Verify optional reports and controls. No approval inferred. |
| AGPL and Store distribution | **Open.** Retain AGPL. Check the actual customer and developer agreements, source rights, .NET Native and WinUI obligations. Consider MPL only if AGPL proves impractical and permissions are obtained. |
| Xbox engine and servicing | **Documented, runtime unverified.** Retain [C# UWP and WinUI 2](https://learn.microsoft.com/en-us/microsoft-edge/webview2/get-started/winui2). [WebView2 lists Xbox](https://learn.microsoft.com/en-us/microsoft-edge/webview2/), but that does not establish certification. Confirm 10.2.1 Chromium/Gecko eligibility, upstream lag ≤2 major versions, faster security fixes, component licensing and site consistency. Compare actual installed engine builds against upstream over time. An SDK version and a single version string are insufficient. No legacy fallback. |
| Private Store path and public certification | **Process documented, acceptance unknown.** Confirm Xbox Series X private acquisition, account/name, classification and future identity reuse. Public approval is separate. |
| Controller and Y | **Portable transitions tested.** First-pad polling on a 20 ms UI timer cannot guarantee capture, exclusive consumption or DOM focus under fullscreen. Verify live input on Series X and across activation and reconnection. |
| Stream continuity, embeds and media | **Open.** The model avoids reload on a live return. Check page focus and position on hardware. A committed detour can require a reload. Embedded X control, HLS, DASH, MSE, audio and protected playback remain unverified. |
| Resource limits and lifecycle | **Partly addressed.** Keep two views at most. Refuse or discard the disposable one on reported High/OverLimit pressure. Verify actual budget, graphics and web process costs, suspension and cold recovery. |
| Download and file containment | **Partly addressed.** Cancel [DownloadStarting](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2downloadstartingeventargs) and [SaveAsUIShowing](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2saveasuishowingeventargs). Keep fixture-only navigation, disabled external schemes, permissions and context menus. Verify attachments, PDF, blob/data, copy, pickers and save shortcuts on device before any web expansion. |
| Filtering, rights and age controls | **Open.** No real lists, remote pages or unauthorized streams. Confirm application of [Store policies](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies) 10.10.1, 10.13.4 and 11.11.3 before external content. Evidence for the synthetic 403 is insufficient to claim real ad protection or improvement over Edge. |
| Hardware coverage | **None verified.** Test the maintainer's available Series X in normal Retail Mode first. Defer Series S and One variants until the first run is reviewed. |

## Restricted prototype review

The baseline is draft PR #1 at `9e7d8bd8687145bf14af88d54ca0d178268fc5f2`. The current [PR checks](https://github.com/CouchBrowse/CouchBrowse/pull/1/checks) identify the reviewed revision. The Ubuntu job runs the 13 original groups plus eight regressions and static checks. The Windows job verifies unsigned x64 packaging, manifest, capabilities and selected payload entries. Neither job launches the UWP host.

- A simulated press at 10 ms followed by a released sample at 900 ms reproduced a false purge on the original controller. A purge now requires a down sample at least 650 ms after the first down. Ambiguous releases favor a single return. A brief press entirely between samples can still be missed.
- A child could finish initializing after Y went down but before release. Focus would change and the original controller would discard the release. The [session](../src/Core/ProbeSession.cs) invalidates pending allocations on press, detour, deactivation and pressure. Recheck the source, capacity and cancellation after the asynchronous allocation. Reject inactive, duplicate and non-gesture requests.
- A detour could start before the previous completion-only checkpoint update. Track its navigation ID, ignore stale completions and observe SourceChanged. Y during an in-flight detour requests the protected fixture. A clean return reuses the live control.
- Release the secondary on [memory pressure](https://learn.microsoft.com/en-us/uwp/api/windows.system.memorymanager.appmemoryusageincreased). Suspend polling on suspension or deactivation and require neutral input when rearmed. A repeated active notification previously swallowed an in-progress Y press in a simulated sequence. Reset only on a real activation transition. Retain the last sampled shortcut beside the counter so it can be checked after fullscreen exits. The model protects the root. OS termination, web-process failure and in-page focus recovery remain physical risks.
- Restrict child frames to two packaged paths. Keep download cancellation and add a separate Save As guard. Static checks cover handler wiring and settings. They cannot prove runtime enforcement. Initialization reports the failing step, runtime version when available and HRESULT with retry. Do not proceed to navigation if a required guard cannot register.
- The Windows job now distinguishes bundled code from declared frameworks. No artifacts are distributed. No changes to LICENSE, capabilities, engine choice or public browsing scope.

## Phase 0.2 proposal only

Build a complete but narrowly scoped **local controller and playback test** if the maintainer authorizes it. Clarify with Microsoft whether that purpose is acceptable for a private Store submission. Describe the restricted scope accurately, including the intended future browser. Do not use a different category or a dormant web switch to evade review.

1. Supply a short rights-cleared local clip with meaningful controls, native visible focus, A select, B exit fullscreen/back, X playback, Y recovery and shoulder cycling. Include one deliberate child and controlled detour. Keep the two-view cap and local-only results. Give the user a repeatable test, visible outcome, retry and exit.
2. Remove download generation, remote-looking diagnostics and unnecessary test controls from the candidate. Keep negative tests in the development harness. Preserve all file, navigation, permission and origin protections. No URL entry, external browsing, telemetry, accounts, paid services or filter subscriptions.
3. Make runtime or process failure recoverable, add accessible privacy and open-source notices, test user switching and verify first-run controller operation on Windows. Add an isolated Store-upload build path only after identity and license clearance. Keep the PR workflow unsigned and secret-free.
4. Require the maintainer's written privacy decision, cleared distribution rights, confirmed private route, complete listing, assets, Windows smoke results, WACK and separate submission authority before Partner Center delivery. Use manual publication hold. Record the Series X results before any expansion. If user value or policy cannot be satisfied in this bounded scope, stop for a decision.

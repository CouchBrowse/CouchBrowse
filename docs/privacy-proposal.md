# Privacy decision and draft notice

**Pending maintainer approval.** The original zero-telemetry requirement remains in force. Neither this document nor the probe's Start button constitutes a waiver or user consent to optional collection.

## Recommended project rule

CouchBrowse must contain no telemetry, analytics, advertising, tracking, identifiers for measuring use or developer-operated data collection. No accounts, telemetry endpoints, third-party analytics SDKs, diagnostic uploads or remote configuration. Permit only disclosed Microsoft platform and WebView2 processing beyond app control that the maintainer explicitly accepts. Preserve SmartScreen, valid certificate checks, TLS, the sandbox, origin isolation and all security protections. Never enable optional diagnostics on behalf of a user. Disable optional app-controlled collection where supported. Document choices controlled by the user or OS.

Approval would remove the categorical conflict with **required** Microsoft diagnostics. It would not automatically cover optional crash reports, Store analytics available to publishers, optional OS settings or any new vendor. Verify actual Series X behavior, disable avoidable processing and record the exact accepted exceptions. If the maintainer rejects the change or an unavoidable data flow falls outside it, the telemetry gate stays closed. Do not advertise zero telemetry.

## Evidence and practical limits

- [WebView2 privacy](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/data-privacy) distinguishes required data from optional API, SDK, initialization and browser diagnostics. Windows 10/11 settings documented there are not proof of identical Xbox controls. Microsoft describes crash minidumps and SmartScreen notice requirements. [SmartScreen](https://learn.microsoft.com/en-us/legal/microsoft-edge/privacy#smartscreen) can send URLs and associated information to Microsoft for reputation checks. Do not suppress it.
- [WinUI 2 limitations](https://learn.microsoft.com/en-us/microsoft-edge/webview2/platforms/winui2-uwp) exclude CoreWebView2EnvironmentOptions. Do not promise the custom crash reporting switch or force unsupported runtime flags. No browser diagnostic interception, custom crash reporter or developer endpoint. Verify WinUI and .NET data clauses as part of the dependency review.
- The probe keeps counters, runtime version, memory and errors in process for local display. Password autosave, autofill, host objects, web messaging, dev tools and default browser context menus are off. The manifest requests no capabilities. WebView2 can maintain its own [local data folder](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/user-data-folder). An empty capability list does not rule out platform traffic or persistent data. Disable optional Store backup inclusion. Avoid tester exports or collection of raw console logs.
- Before any private submission identify the responsible publisher, confirm purposes, recipients, legal basis, retention and controls for each flow. Verify actual Xbox menu paths, optional data controls, local deletion and user separation. Determine what review and crash information the Store exposes to the publisher. Do not enable optional analytics. If consent is legally or contractually required, provide specific opt-in and withdrawal before processing. A generic notice cannot substitute for consent. Check [policy 10.5](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies).

## Draft for the limited candidate

> **CouchBrowse private controller and playback test**  
> Publisher [verified legal name] · Effective [date] · Contact [support or privacy address]
>
> This test uses locally packaged video and pages. You do not need a CouchBrowse account. CouchBrowse has no ads, tracking or developer analytics. It uses your controller input to operate the test. It displays session counters, memory usage, runtime version and error codes locally. CouchBrowse does not upload those results to its developers.
>
> Microsoft operates Xbox, the Store and the Edge WebView2 runtime. Microsoft processes your Store sign-in and installation and may receive device, diagnostic and crash information. WebView2 collects required diagnostics. Optional processing can depend on your platform settings. This software includes Microsoft Defender SmartScreen, which collects and sends user information to Microsoft, including information used to check the safety of URLs and files. See the [Microsoft Privacy Statement](https://privacy.microsoft.com/privacystatement) and [SmartScreen in User data and privacy in Microsoft Edge](https://learn.microsoft.com/en-us/legal/microsoft-edge/privacy#smartscreen).
>
> CouchBrowse's on-screen results are discarded when its process ends. WebView2 and Xbox may retain local cache or other data beyond a session. [Insert verified Series X data-removal instructions, Microsoft diagnostic choices, Store data recipients and retention details.] For questions or requests about personal data, contact [verified privacy contact]. [Describe any voluntary support correspondence, purpose, protection, retention and deletion rights.]

**Do not publish this draft.** Replace every bracketed item and review it against the actual candidate. Use a public, stable HTTPS URL without tracking and show an accessible notice before WebView2 initialization and from within the app. If later opening external sites, revise the notice and Store responses first for third-party requests, cookies, history, exceptions, downloads, account data and local deletion. Microsoft does not provide a substitute [app privacy policy](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/support-info).

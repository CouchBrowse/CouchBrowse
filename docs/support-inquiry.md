# Microsoft support inquiry · draft only

**Routing.** Follow [Windows Program support](https://learn.microsoft.com/en-us/windows/apps/develop/support#partner-center-and-store-support). For app management use the Microsoft Engage Center form for [personal Microsoft accounts](https://aka.ms/DevCenterSupportMSA) or [Entra ID](https://aka.ms/DevCenterSupport), signed in with the enrolled Windows Program account. Choose **Windows Apps & Games → App management** and the closest subtopic. Microsoft says there is no unsigned public case submission. Entra users can use Partner Center → AI Assistant and Support → Contact Support for Windows enrollment or profile issues. Reserve reportapp@microsoft.com for specific certification failures. For technical reproduction or documentation questions only use the [WebView2 team's channels](https://learn.microsoft.com/en-us/microsoft-edge/webview2/contact). Omit private identity information from public issues.

## Message for the maintainer

**Subject — Xbox Series X Retail Mode, private UWP WebView2 test and browser policy**

We are evaluating CouchBrowse, a free open-source controller-first Xbox browser. Our proposed first private non-game app is a self-contained x64 C# UWP / WinUI 2 player with packaged synthetic pages, no general web entry, no file export, no accounts or developer analytics. It tests playback, fullscreen and returning from a second view. We would like to use one invited personal account on a retail Series X.

1. Is an initial Xbox-only Private audience submission appropriate for this bounded tool? Can it later become a public browser under the same identity? How should the invited user acquire it on Series X, and what evidence or additional review is required?
2. Does the Xbox system WebView2 runtime qualify under 10.2.1 for a new browser? Which versions and dependencies ship on Series X, Series S and Xbox One? How can we verify Chromium currency, patch cadence and supported download, fullscreen and request events?
3. Which diagnostics, crash reports and SmartScreen data are unavoidable on retail Xbox? Which optional controls and disclosures apply to WinUI 2?
4. How do 10.10.1, 10.13.4 and 11.11.3 apply to user-controlled third-party request filtering, cosmetic blocking, tab recovery, web sign-in, file containment and family-safe content controls?
5. Can WiZ3RD Libre be the publisher display name under our verified account type [supply legal status]? Can you provide the official App Developer Agreement v8.11, its incorporated Standard Application License Terms and applicable Xbox and WebView2 terms? Which FOSS clauses apply to a private non-game Xbox submission, and which customer rights or restrictions remain mandatory? Can we use Additional license terms for AGPLv3 and source access while preserving separate Microsoft component terms? Are other Store restrictions mandatory?

Please route policy and platform questions to the relevant teams and link the applicable written requirements.

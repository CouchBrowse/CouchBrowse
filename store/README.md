# Private Store preparation

The first candidate is a small playback and recovery test for Xbox Series X. Use the original Phase 0.1 [Partner Center field checklist](../docs/series-x.md) and the updated [acceptance procedure](../docs/phase-02.md#series-x-acceptance). Distribution requires separate authorization and the compliance decisions below.

## Identity and upload recipe

Copy [identity.template.json](identity.template.json) to an untracked location as a checklist. Only the verified maintainer can obtain the following values from the reserved app in Partner Center.

| Field | Source |
| --- | --- |
| Name | Product management → Product identity → Package/Identity/Name |
| Publisher | Product identity → Package/Identity/Publisher, including the full distinguished name |
| PublisherDisplayName | Product identity → Package/Properties/PublisherDisplayName. Confirm legal eligibility to use WiZ3RD Libre. |
| DisplayName | The actual reserved Store product name. Confirm the display name before creating artwork. |
| Privacy and support | Verified legal publisher, privacy contact, support URL, hosted policy URL, effective date and applicable market. |
| License | Approved Store terms URL with exact corresponding source, notices and applicable Microsoft component terms. |

Keep `Windows.Universal`, x64 Release, SDK 22621 and minimum 19041 pending actual Series X runtime verification. Select the Xbox device family in Partner Center. Store upload requires the last component of the package version to be zero. Preserve the single-user manifest default and empty capability set. Check that the Store-associated package includes the candidate pages and local clip, without development fixtures or diagnostic hooks that collect or upload data.

After authorization and clearance, use Visual Studio 2022 with UWP and the matching Store account. Associate the project with the reserved app in a private staging checkout. Compare the generated manifest and package metadata with [Product identity](https://learn.microsoft.com/en-us/windows/apps/publish/view-app-identity-details). Use **Publish → Create App Packages → Microsoft Store**, select the reserved app and Release x64, and generate a Store upload. Apply the [app package requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements). The regular CI job builds the local unsigned package. Its manifest identity is for local validation. Microsoft signs the Store package after certification.

## Draft Store listing

**Description**

CouchBrowse is a controller-first playback test for Xbox Series X. Play a silent sample video, open a controlled secondary view and return to the player with Y. Try fullscreen, embedded playback and recovery after a page detour. The test uses media and pages packaged with the app. Runtime version, memory and input results appear on the screen.

Free. A controller is required. The Microsoft Store handles private acquisition through an invited personal Microsoft account. CouchBrowse has no account, ads or developer analytics. Review the privacy notice for Microsoft WebView2 diagnostics and SmartScreen.

**Category and audience** — Choose the matching non-game category from the portal, Free, Private audience, invited Series X account, Xbox selected and manual publishing hold. Complete IARC against these packaged pages, capabilities and content.

**Features**

- Play or pause with X. Use A and directional controls to move between visible buttons.
- Use B to exit fullscreen or return to the main player. Tap Y to close a secondary. Hold Y to clear it.
- Use LB or RB to switch between open views. Compare the playback position before and after recovery.
- Exercise controlled pop-up blocking and a local page detour.

**Store assets**

Package logos are in `src/Probe/Assets`. Draft [poster](art/poster-720x1080.png), [box art](art/box-1080x1080.png), [titled hero](art/hero-1920x1080.png) and [untitled square](art/promo-1080x1080.png) use the original app mark. Review the title after reservation. Capture an actual 1920 × 1080 build for the listing when a representative Windows or Series X session is available. Suggested captures show the main player with focus, fullscreen, secondary recovery and privacy. The 584 × 800 Xbox key art with the required branding bar remains pending after name confirmation. Use the approved publisher mark, no Xbox mark or branding treatment without the applicable guidance. Check current image requirements before upload. [Microsoft Store artwork requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images)

## Draft certification notes

This private non-game candidate is a bounded test of controller playback and recovery. It uses only packaged, synthetic, silent video and locally mapped pages. It has no address bar, external content, file export, account or credential prompt. The first screen discloses Microsoft platform processing. Use A to dismiss that notice and select Start playback test. X plays and pauses. Check position displays progress. Select Fullscreen, then use B to exit. Open secondary, switch with LB or RB, and tap Y to return to the existing video. Repeat with a hold of at least 650 ms. Block pop-ups exercises cancelled window requests. Try a detour replaces the local page. B or Y then recovers the protected fixture with a possible playback restart. End test clears the session. All results are on-screen. Store sign-in is required for acquisition. There is no app-specific login.

Add the submitted build number, supported market, dated validation results and any known limitations before submission. Use the approved [privacy disclosure](../docs/privacy-proposal.md), completed with verified publisher details. Include source and notice locations in the applicable listing fields.

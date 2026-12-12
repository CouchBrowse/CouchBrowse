# CouchBrowse

A proposed free, open-source Xbox browser for watching web video with a controller. The first question is whether **Y can get a viewer back to a live player** even when a page opens several windows or changes its own address.

**Phase 0.2 · Review checkpoint.** The package plays a locally generated silent clip and exercises controller navigation, fullscreen and recovery. X plays or pauses, Y returns, held Y clears the secondary, LB/RB switch views, A selects and B backs out. The privacy notice, player and diagnostics are accessible through native controls. Private Store submission is on hold.

[Phase 0.2 decision and Series X procedure](docs/phase-02.md) · [Draft Store listing and packaging configuration](store/README.md) · [Privacy notice](docs/privacy-proposal.md) · [License review](docs/licensing.md) · [Microsoft inquiry](docs/support-inquiry.md)

## Run the checks

With the .NET SDK pinned in [global.json](global.json) and Python 3, from the repository root run

```sh
dotnet run --project tests/Portable.csproj -c Release
python3 tests/check_package.py
```

These exercise the same C# state machine compiled into the probe and check its manifest and fixture inventory. They need no Xbox, browser runtime or third-party test framework.

[GitHub Actions](.github/workflows/phase0.yml) runs these checks on Ubuntu and builds Release x64 on Windows for pull requests to main and pushes to main. To reproduce the packaging check on Windows, use VS 2022 with UWP development, .NET Native, C++ UWP tools and Windows SDK 10.0.22621.0, PowerShell 7 and access to NuGet.org.

```powershell
./build.ps1
```

The script restores exact direct package versions and verifies a fresh unsigned MSIX under `src/Probe/AppPackages/`. It checks x64, capabilities, the executable, WebView2 wrapper, manifest, fixture and media payload, and logs framework and binary names. Runner images and transitive packages may change. This is a repeatable procedure, without a byte-for-byte reproducibility claim. CI retains no binary. The local package identity supports Windows validation only. Store association and verified publisher values are documented separately. Run `./tools/validate-windows.ps1 -RunWack` from an elevated Windows PowerShell session to attempt installed-app smoke and WACK. Use `./build.ps1 -DevelopmentHarness` to restore the deliberate download and synthetic interception controls for development checks. Rebuild the default candidate before running the smoke test.

## Repository map

| Path | Purpose |
| --- | --- |
| [src/Core](src/Core) | Portable tab graph, recovery checkpoint and button transitions |
| [src/Probe](src/Probe) | C# UWP host, WinUI 2 WebView2, controller polling, manifest and tile assets |
| [fixtures](fixtures) | Generated muted H.264 pattern and development-only negative fixtures |
| [src/Probe/Playback](src/Probe/Playback) | Candidate pages and local playback script |
| [store](store) | Private listing draft, certification notes and identity checklist |
| [tests](tests) | Behavioral suite and packaging checks |
| [docs](docs) | Evidence, limitations, design, licensing and console protocol |

The development harness HTML can be explored with `python3 -m http.server 4671 --bind 127.0.0.1 --directory fixtures` and `http://127.0.0.1:4671/`. One frame uses localhost as a distinct origin. Desktop browsers apply their own pop-up rules. The request and download buttons test host intervention only inside the probe. In a regular browser the latter can save a small text file.

## Privacy and licensing

No CouchBrowse telemetry, account, ad service, subscription, remote list or backend. WebView2 has [Microsoft-managed diagnostics and SmartScreen](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/data-privacy). Zero telemetry across the stack cannot be promised. See the [licensing review](docs/licensing.md) before distributing any build.

CouchBrowse source is under [GNU AGPL v3](LICENSE). Intended publisher **WiZ3RD Libre**. No Store registration, endorsement or certification is implied.

## Fixture provenance

The six-second clip contains only FFmpeg's synthetic test pattern. Regenerate it from the repository root with FFmpeg and libx264 in an empty destination.

```sh
ffmpeg -f lavfi -i testsrc2=size=320x180:rate=15 -t 6 -an -c:v libx264 -pix_fmt yuv420p -crf 31 -movflags faststart fixtures/pattern.mp4
```

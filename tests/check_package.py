"""Static tripwires for the local probe. These are not a security review."""
import pathlib
import xml.etree.ElementTree as xml

root = pathlib.Path(__file__).resolve().parents[1]
manifest = xml.parse(root / "src/Probe/Package.appxmanifest")
assert not manifest.findall(".//{*}Capabilities")
assert manifest.find(".//{*}TargetDeviceFamily").get("Name") == "Windows.Universal"
for path in root.rglob("*"):
    if ".git" not in path.parts:
        assert path.suffix.lower() not in {".pfx", ".p12", ".key", ".cer", ".pem"}, path
assert {p.name for p in (root / "fixtures").iterdir()} == {
    "index.html", "player.html", "child.html", "popup.html", "detour.html", "pattern.mp4"
}
print("Manifest, fixture inventory and key file checks passed")

# Assert that both native cancellation surfaces are registered before returning any view.
host = (root / "src/Probe/App.xaml.cs").read_text()
factory = host.split("async Task<WebView2> CreateView", 1)[1].split("return view;", 1)[0]
for event, suppress in [("DownloadStarting", "Handled"), ("SaveAsUIShowing", "SuppressDefaultDialog")]:
    handler = factory.split(f"web.{event} +=", 1)[1].split("};", 1)[0]
    assert "e.Cancel = true;" in handler and f"e.{suppress} = true;" in handler, event
for setting in ["AreHostObjectsAllowed", "IsWebMessageEnabled", "AreDefaultContextMenusEnabled",
                "AreBrowserAcceleratorKeysEnabled", "IsPasswordAutosaveEnabled", "IsGeneralAutofillEnabled"]:
    assert f"settings.{setting} = false;" in factory, setting
assert "IsReputationCheckingRequired = false" not in host
print("Static WebView2 download and settings checks passed")

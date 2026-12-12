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

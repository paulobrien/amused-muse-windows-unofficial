"""Check the evidence markers in docs/parity.md without mounting or running Muse."""

import argparse
import hashlib
import json
from pathlib import Path
import plistlib
import re
import shutil
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
BASE = "Muse Installer/Muse.app/Contents/"
REFERENCE = "f0690b365170f09578912dd73fe9e3c3c3db34dbda7daa5453f40759322aa7f6"


def check(image, report):
    seven = shutil.which("7z") or shutil.which("7zz")
    if not seven:
        raise RuntimeError("Install 7-Zip with HFS+ support and put 7z or 7zz on PATH.")

    with image.open("rb") as f:
        digest = hashlib.file_digest(f, "sha256").hexdigest()
    print(f"{image.name}  SHA-256 {digest}")
    if digest != REFERENCE:
        print("Different image from the 16.1 baseline. Recheck the meaning of every match.")

    def run(*args):
        return subprocess.check_output([seven, *args])

    listing = run("l", "-slt", "-sccUTF-8", str(image)).decode("utf-8")
    paths = {line[7:].replace(chr(92), "/"): line[7:] for line in listing.splitlines()
             if line.startswith("Path = ")}
    files = {p[len(BASE):]: name for p, name in paths.items() if p.startswith(BASE)}

    def read(path):
        # Only stream named entries to memory. Never materialise archive paths on disk.
        return run("x", "-so", str(image), files[path])

    info = plistlib.loads(read("Info.plist"))
    app = read("MacOS/Muse")
    html = read("Resources/hatch/index.html")
    ui = json.loads(read("Resources/hatch/i18n/en_GB.json"))["en_GB"]
    config = json.loads(read("Resources/hatch/metaconfig.json"))["clientParameters"]
    keys = {param["key"] for param in config.values()}
    print(info["CFBundleIdentifier"], info["CFBundleShortVersionString"], "build",
          info["CFBundleVersion"], "minimum macOS", info["LSMinimumSystemVersion"])
    if app.startswith(bytes.fromhex("cafebabe")):
        count = struct.unpack_from(">I", app, 4)[0]
        arch = {0x1000007: "x86_64", 0x100000C: "arm64"}
        cpus = [struct.unpack_from(">I", app, 8 + 20 * i)[0] for i in range(count)]
        print("Mach-O slices:", ", ".join(arch.get(c, hex(c)) for c in cpus))
    locales = sum(p.startswith("Resources/hatch/i18n/") and p.endswith(".json") for p in files)
    native = sum(p.endswith(".lproj/Localizable.strings") for p in files)
    print(f"{len(app):,} executable bytes, {len(html):,} HTML bytes")
    print(f"{locales} web locales, {native} native string tables, {len(ui):,} en_GB keys,"
          f" {len(config)} configuration entries")

    sources = {"N": app, "H": html, "W": ui, "P": info, "R": files, "C": keys}
    content = report.read_text(encoding="utf-8")
    markers = set(re.findall(r"`([A-Z]):([^`\n]+)`", content))
    if not markers:
        raise RuntimeError("No evidence markers in the report.")
    missing = []
    for kind, value in sorted(markers):
        source = sources[kind]
        marker = value.encode() if isinstance(source, bytes) else value
        if marker not in source:
            missing.append(f"{kind}:{value}")
    print(f"Found {len(markers) - len(missing)}/{len(markers)} unique markers."
          " Presence does not establish that a feature is enabled.")
    for marker in missing:
        print("Missing:", marker)
    return int(bool(missing))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("image", type=Path, nargs="?", default=ROOT / "resources/Muse-16.1.dmg")
    args = parser.parse_args()
    try:
        sys.exit(check(args.image.resolve(), ROOT / "docs/parity.md"))
    except (OSError, ValueError, KeyError, RuntimeError, struct.error,
            plistlib.InvalidFileException, subprocess.CalledProcessError) as exc:
        sys.exit(f"Cannot check image or report: {exc}")

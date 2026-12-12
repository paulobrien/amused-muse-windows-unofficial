"""Build Amused or the offline x64 WebView2 preview using Windows' .NET Framework compiler."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import tempfile
import urllib.request
import zipfile

from check_muse import BASE, REFERENCE, ROOT
from companion_icon import make_icon

OUT = ROOT / "build"
PACKAGE = ROOT / "WebView2.nupkg"
VERSION = "1.0.3537.50"
URL = ("https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/"
       f"{VERSION}/microsoft.web.webview2.{VERSION}.nupkg")
PACKAGE_HASH = "5ea526bbd728adda0da4d31219267e96460494a427e4894c4e09d9f320f4b9aa"


def checksum(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def extract(image):
    if checksum(image) != REFERENCE:
        raise ValueError("Expected the reviewed Muse 16.1 DMG. Check this build before changing the pin.")
    seven = shutil.which("7z") or shutil.which("7zz")
    if not seven:
        raise RuntimeError("7-Zip is required on PATH.")
    listing = subprocess.check_output(
        [seven, "l", "-slt", "-sccUTF-8", str(image)]).decode("utf-8")
    prefix = BASE + "Resources/hatch/"
    entries = {}
    for line in listing.splitlines():
        if line.startswith("Path = "):
            name = line[7:].replace("\\", "/")
            if name.startswith(prefix):
                rel = name[len(prefix):]
                if re.fullmatch(r"index\.html|metaconfig\.json|i18n/[a-zA-Z_]+\.json", rel):
                    entries[rel] = line[7:]
    if len(entries) != 56 or not {"index.html", "metaconfig.json", "i18n/en_GB.json"} <= entries.keys():
        raise ValueError("Unexpected web resource list")
    with tempfile.TemporaryDirectory(dir=OUT) as staging:
        subprocess.run([seven, "x", "-bd", "-bso0", "-o" + staging, str(image),
                        *entries.values()], check=True)
        source = Path(staging) / prefix
        page = (source / "index.html").read_bytes()
        if b"data-endo-chunks" not in page or b"__hatchWindowsApp" not in page:
            raise ValueError("No embedded desktop application found")
        for name in entries:
            if name.endswith(".json"):
                json.loads((source / name).read_bytes())
        for name in entries:
            dest = OUT / "web" / name
            dest.parent.mkdir(exist_ok=True, parents=True)
            # 7-Zip preserves the read-only bit from this HFS+ image.
            (source / name).chmod(stat.S_IWRITE)
            if dest.is_file() and not dest.is_symlink():
                dest.chmod(stat.S_IWRITE)
            os.replace(source / name, dest)
    print(f"Extracted {len(entries)} original resources, {page.count(b'//# endo-chunk=')} modules")
    print("index.html SHA-256", hashlib.sha256(page).hexdigest())


def restore():
    if not PACKAGE.exists():
        print("Downloading Microsoft WebView2 SDK", VERSION)
        with tempfile.TemporaryDirectory(dir=OUT) as temp:
            download = Path(temp) / PACKAGE.name
            urllib.request.urlretrieve(URL, download)
            if checksum(download) != PACKAGE_HASH:
                raise ValueError("Downloaded package hash mismatch")
            os.replace(download, PACKAGE)
    if checksum(PACKAGE) != PACKAGE_HASH:
        raise ValueError("Incorrect WebView2 package hash. Expected " + VERSION)
    with zipfile.ZipFile(PACKAGE) as sdk:
        for name in ("lib/net462/Microsoft.Web.WebView2.Core.dll",
                     "lib/net462/Microsoft.Web.WebView2.WinForms.dll",
                     "runtimes/win-x64/native/WebView2Loader.dll", "LICENSE.txt"):
            dest = OUT / Path(name).name
            content = sdk.read(name)
            if not dest.exists() or dest.read_bytes() != content:
                dest.write_bytes(content)


def compile_host(connected=False, profile_test=False, shell_test=False, release=False):
    csc = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    app = "Connected" if connected else "Preview"
    output = "ProfileCheck.exe" if profile_test else "AmusedConnected.exe" if connected else "MusePreview.exe"
    src = ROOT / ("tools/ProfileCheck.cs" if profile_test else f"host/{app}.cs")
    resources = [] if connected or profile_test else [f"/resource:{ROOT / 'host/boot.js'},boot.js"]
    extra = []
    if not profile_test:
        make_icon(OUT / "Companion.ico")
        extra = ["/win32icon:Companion.ico", f"/win32manifest:{ROOT / 'host/Windows.manifest'}",
                 str(ROOT / "host/Chrome.cs")]
        speech = Path(os.environ["WINDIR"]) / "Microsoft.NET/assembly/GAC_MSIL/System.Speech"
        extra += [f"/r:{next(speech.glob('v4.0_*/System.Speech.dll'))}",
                  str(ROOT / "host/DraftPad.cs"), str(ROOT / "host/PadControls.cs")]
        if not connected:
            extra.append("/r:System.Web.dll")
    if connected:
        resources.append("/resource:LICENSE.txt,WebView2.LICENSE.txt")
        resources.append(f"/resource:{ROOT / 'LICENSE'},Amused.LICENSE.txt")
        gac = Path(os.environ["WINDIR"]) / "Microsoft.NET/assembly/GAC_MSIL"
        meta = Path(os.environ["WINDIR"]) / "System32/WinMetadata"
        for lib in ("System.Runtime", "System.Runtime.InteropServices.WindowsRuntime"):
            extra.append(f"/r:{next((gac / lib).glob('v4.0_*/' + lib + '.dll'))}")
        for lib in ("Windows.UI", "Windows.Foundation", "Windows.Data"):
            extra.append(f"/r:{meta / (lib + '.winmd')}")
        extra += ["/r:System.Runtime.WindowsRuntime.dll", "/r:System.Net.Http.dll", "/r:System.Web.Extensions.dll",
                  str(ROOT / "host/Settings.cs"), str(ROOT / "host/Alerts.cs"), str(ROOT / "host/Recovery.cs")]
        extra += ["/r:System.Xml.Linq.dll", str(ROOT / "host/Release.cs"), str(ROOT / "host/Launcher.cs"),
                 str(ROOT / "host/CompanionMenus.cs"), str(ROOT / "host/WindowsShell.cs"),
                 str(ROOT / "host/WebFeatures.cs")]
    if release or shell_test:
        extra += ["/define:SINGLE_FILE"]
        for name in ("Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll"):
            resources.append(f"/resource:{name},WebView2.{name}")
    if release:
        (ROOT / "release").mkdir(exist_ok=True)
        output = ROOT / "release/Amused.exe"
        extra.append("/main:Release")
    if shell_test:
        output = "ShellCheck.exe"
        extra = ["/main:ShellCheck", "/define:SHELL_TEST", f"/resource:{ROOT / 'tools/sample-chat.html'},sample.html",
                 *extra, str(ROOT / "tools/ShellCheck.cs")]
    subprocess.run([str(csc), "/nologo", "/codepage:65001", "/target:winexe", "/platform:x64", "/optimize+",
                    "/r:Microsoft.Web.WebView2.Core.dll", "/r:Microsoft.Web.WebView2.WinForms.dll",
                    "/r:System.Windows.Forms.dll", "/r:System.Drawing.dll",
                    *resources, f"/out:{output}", *extra, str(src)],
                   check=True, cwd=OUT)
    print("Built", OUT / output)
    if release:
        output.with_suffix(".exe.sha256").write_text(f"{checksum(output)}  {output.name}\n", encoding="ascii", newline="\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--host-only", action="store_true", help="Recompile using previously restored files")
    modes.add_argument("--connected-only", action="store_true", help="Build just the online companion, no DMG needed")
    modes.add_argument("--shell-test", action="store_true", help="Build the isolated shell and profile tests")
    modes.add_argument("--release", action="store_true", help="Build release/Amused.exe without the DMG")
    args = parser.parse_args()
    OUT.mkdir(exist_ok=True)
    if args.release:
        restore()
        compile_host(connected=True, release=True)
        raise SystemExit
    if args.shell_test:
        restore()
        compile_host(connected=True, shell_test=True)
        compile_host(profile_test=True)
        raise SystemExit
    if not args.host_only:
        if not args.connected_only:
            extract(ROOT / "resources/Muse-16.1.dmg")
        restore()
    if not args.connected_only:
        compile_host()
    compile_host(connected=True)

"""Index shipped UI type metadata and cross-check the web contract with the offline host."""
import csv
import json
import re
import shutil
import struct
import subprocess
from check_muse import BASE, REFERENCE, ROOT
from build_preview import checksum, OUT

def executable():
    image = ROOT / "resources/Muse-16.1.dmg"
    if checksum(image) != REFERENCE:
        raise ValueError("This parser targets the reviewed 16.1 build.")
    data = subprocess.check_output([shutil.which("7z") or "7zz", "x", "-so", str(image),
        (BASE + "MacOS/Muse").replace("/", "\\")])
    magic, count = struct.unpack_from(">II", data)
    if magic != 0xcafebabe:
        raise ValueError("Missing universal header")
    for i in range(count):
        cpu, _, start, size, _ = struct.unpack_from(">IIIII", data, 8 + 20*i)
        if cpu == 0x1000007:
            return data[start:start+size]
    raise ValueError("No x86-64 image")


def swift(data):
    # All relative pointers below are confined to the file-backed __TEXT segment.
    def u32(off):
        return struct.unpack_from("<I", data, off)[0]
    pos, sections = 32, {}
    for _ in range(u32(16)):
        cmd, length = struct.unpack_from("<II", data, pos)
        if cmd == 25 and data[pos+8:pos+15] == b"__TEXT\0":
            assert struct.unpack_from("<Q", data, pos+40)[0] == 0
            end = struct.unpack_from("<Q", data, pos+48)[0]
            for s in range(pos+72,pos+length,80):
                name = data[s:s+16].split(b"\0")[0].decode()
                size,offset = struct.unpack_from("<QI",data,s+40)
                sections[name] = (offset,offset+size)
        pos += length

    def relative(off):
        n = struct.unpack_from("<i", data, off)[0]
        dst = off + n
        return dst if n and 0 < dst < end else None

    def name_at(off):
        p = relative(off)
        if p:
            z = data.find(b"\0", p, p+256)
            if z >= p:
                return data[p:z].decode("utf-8","replace")
        return ""

    types = []
    a,b = sections["__swift5_types"]
    for offset in range(a,b,4):
        p = relative(offset)
        if not p or p%4:
            continue
        kind = {16:"class",17:"struct",18:"enum"}.get(u32(p)&31)
        if not kind:
            continue
        parts = [name_at(p+8)]
        parent = relative(p+4)
        for _ in range(16):
            if not parent or parent%4: break
            tag = u32(parent)&31
            if tag in (0,16,17,18):
                parts.append(name_at(parent+8))
            if tag == 0: break
            parent = relative(parent+4)
        if parts[-1] != "Endo": continue
        fields = []
        f = relative(p+16)
        lo,hi = sections["__swift5_fieldmd"]
        if f and lo <= f <= hi-16:
            stride,n = struct.unpack_from("<HI",data,f+10)
            if stride >= 12 and f+16+stride*n <= hi:
                fields = [name_at(f+24+i*stride) for i in range(n)]
        types.append((".".join(reversed(parts[:-1])),kind,fields))
    return types

# Ordered, approximate ownership hints. No payloads or executable snippets in outputs.
GROUPS = {
    "Account and service": r"auth|login|signin|signup|logout|session|account|token|passkey|cvm|vault|recovery|gateway|vesta|secret|subscription|activat|checkout|wallet|card|payment|credential|pinchange|password|vm|entitle|lease|verification|attest|identity|keychain|disconnect|connectio|reconnect|nodegateway",
    "Voice and dictation": r"dictat|audio|voice|call|microphone|speech|caption|tts|opus|duplex|voyager|pushToTalk",
    "Files and connectors": r"connector|filesystem|blockedfolder|download|upload|file|mail|contact|calendar|note[sW]|reminder|message[sD]|imessage|whatsapp|attachment|photo|media|location|camera|pdf",
    "Browser and control": r"browser|chrome|blocked|permission|cua|computer|scriptAccess|control|screen|trustedPaste|clipboard|automation|locked|appAccess|localApp|capture|script|systemrun",
    "Windows and preferences": r"shortcut|settings|theme|appearance|window|keyboard|hotkey|awake|floating|startup|loginItem|menuBar|notification|update|preferences|launch|drag|dock|layout|badge|presence|attention|timeSpent|userActivity|engage|durable|device|zoom|dark|light|system|optiontap",
    "Chat and work": r"chat|reply|turn|submission|send|composer|space|thread|approval|agent|avatar|task|conversation|model|reaction|status|stream|history|unsent|draft",
    "Onboarding and support": r"telemetry|log|debug|onboard|firstRun|analytics|help|invite|support|bug|release|trace|crash|report|config|welcome|metric|diagnos|funnel|impression|exposure",
}
PATTERNS = [(g,re.compile(p,re.I))
            for g,p in GROUPS.items()]
def group(name):
    return next((g for g,p in PATTERNS if p.search(name)), "Other")

STATE_TYPES = """AuthBrowserPurpose AuthBrowserPresentation HatchWebAccountReason
HatchAccountDestination HatchWebAccountOutcome HatchWebSessionRecovery.Outcome
HatchConnectionStatus HatchEmbedSurface AppearanceMode QuickChatLayout HotkeyBinding
ShortcutOptionPolicy.Lane VoiceCallShortcutBinding EndoDictationSnapshot.Phase DictationStartMode
VoiceCallBotState VoiceCallSessionPolicy.JoinState FirstRunCapability FirstRunScreen
FirstRunGrantState SystemPermissionState""".split()


def generate():
    binary = executable()
    types = swift(binary)
    if len(types) != len({name for name,_,_ in types}) or len(types) != 2690:
        raise ValueError("Unexpected Swift metadata in the reference build")
    if checksum(OUT/"web/index.html") != "a9c7430442aee045fc9ca18b11380c6bdd7920b9bc55477382e216ee46635c7a":
        raise ValueError("Build the unmodified 16.1 web bundle first")
    scan = json.loads(subprocess.check_output(["node", str(ROOT/"tools/bridge.cjs")]))
    samples = {s:json.loads((OUT/f"{s}.json").read_text("utf-8-sig")) for s in ("smoke","settings","theme")}
    for screen, sample in samples.items():
        if (not sample["initialized"] or sample["errors"] or sample["loading"] or
            not sample["desktop"] or sample["modules"] != scan["modules"] or not sample.get("methods")):
            raise ValueError(f"Repeat the offline probe for {screen}")
    active = set(samples["smoke"]["methods"])
    if any(active != set(s["methods"]) for s in samples.values()) or active != set(scan["api"]):
        raise ValueError("Runtime and parser member sets differ. Review the bridge.")
    seen = set().union(*(s["actions"] for s in samples.values()))
    if "themeChanged" not in samples["theme"]["actions"]:
        raise ValueError("No theme response. Run the offline probe.")
    # Classify only strings that look like direct host calls as stronger evidence.
    direct = {x.decode() for x in re.findall(rb"endoHatch\??\.([a-zA-Z0-9_]+)\(",binary)}
    literals = {x.decode() for x in re.findall(rb"[A-Za-z][A-Za-z0-9_]*",binary)}
    docs = ROOT/"docs"
    with (docs/"native-types.csv").open("w",encoding="utf-8",newline="") as f:
        out=csv.writer(f)
        out.writerow(["Suggested area","Swift name","Kind","Field or case count"])
        for name,kind,fields in sorted(types,key=lambda t:(group(t[0]),t[0])):
            out.writerow([group(name),name,kind,len(fields)])
    lines = ["# Muse 16.1 desktop interface inventory","",
             "Generated with `python tools/analyse_muse.py` from the pinned image and three offline WebView2 snapshots. "
             "See [interpretation and integration plan](integration.md) and the [native catalogue](native-types.csv).","",
             f"The x86-64 slice yielded {len(types):,} named Endo types. "
             f"All {len(active)} JS desktop members were callable in all three samples. "
             f"{len(active & direct)} have a matching direct call fragment in the Mac binary. "
             f"The parser identified {len(scan['events'])} distinct literal action names across "
             f"{len(scan['desktopModules'])} modules that reference the desktop dispatcher. "
             f"{scan['unresolvedCalls']} call sites could not be resolved statically.","",
             "## Selected native states","",
             "Names come from Swift field descriptors. Declaration order does not establish the order of execution.","",
             "| Enum | Cases |","|---|---|"]
    fields={name:values for name,kind,values in types if kind=="enum"}
    for name in STATE_TYPES:
        lines.append(f"| `{name}` | {', '.join(fields[name])} |")
    lines += ["","## WebView2 evidence","",
              "Actions are unique names observed up to each snapshot. No arguments were recorded. "
              "A recorded action establishes only that the page emitted it.",""]
    for s, sample in samples.items():
        lines.append(f"- **{s}** — {sample['controls']} controls. "+", ".join(sample["actions"]))
    lines += ["","## Desktop contract","",
              "The groups are suggested by name matching. Review assignment before implementation. "
              "For host calls, direct means a call fragment, name means a matching identifier, and dash means neither. "
              "For web messages, the native column tests names only. A match does not establish a working handler. "
              "JS parameter counts are declared arguments of inline functions only. Keys come from literal object properties. "
              "An ellipsis indicates a spread. Values, service details and sensitive argument shapes are omitted. "
              "Counts are lower bounds because indirect, computed and separate named channels may be missed.","",
              "| Area | Native types | Host to page | Page to host | Seen actions |","|---|---:|---:|---:|---:|"]
    groups = [*GROUPS,"Other"]
    api,events=scan["api"],scan["events"]
    for g in groups:
        counts=[sum(group(x)==g for x in items) for items in ([t[0] for t in types],api,events,seen)]
        lines.append("| "+g+" | "+" | ".join(map(str,counts))+" |")
    for g in groups:
        lines += ["",f"### {g}","","| Direction | Name | Native | Offline | Shape hint |","|---|---|---|---|---|"]
        for direction,items in [("Host → page",api),("Page → host",events)]:
            for name in sorted(items,key=str.lower):
                if group(name)!=g: continue
                row=items[name]
                native = "direct" if items is api and name in direct else "name" if name in literals else "—"
                if items is api:
                    evidence = "invoked" if name in ("init","openSettingsTab","setComposerInset","setTheme","restoreComposerText") else "callable"
                    hint = str(row["parameters"])+(" arg" if row["parameters"]==1 else " args") if row["parameters"] is not None else ""
                else:
                    evidence = "emitted" if name in seen else "static"
                    hint = ", ".join(row["keys"]+(["…"] if row["spread"] else []))
                if g == "Account and service": hint = ""
                lines.append(f"| {direction} | `{name}` | {native} | {evidence} | {hint or '—'} |")
    (docs/"desktop-interface.md").write_text("\n".join(lines)+"\n",encoding="utf-8")
    print(lines[4])
    print("Observed only outside literal calls:",sorted(seen-events.keys()))


if __name__ == "__main__":
    generate()

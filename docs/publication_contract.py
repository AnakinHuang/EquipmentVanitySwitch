"""Common player-facing publication checks; not build, runtime or platform evidence."""
import re
from pathlib import Path

SIBLINGS = {
    "MovementSpeedLimiter": ("movement_speed_limiter", "3849511589"),
    "LiveModConfig": ("live_mod_config", "3850561384"),
    "OpacityTransparencyController": ("opacity_transparency_controller", "3850014669"),
    "SummonBuffManager": ("summon_buff_manager", "3854022157"),
    "EquipmentVanitySwitch": ("equipment_vanity_switch", "3854015368"),
}
COLLECTION = "3850056975"
TARGET_VERSION = "4.2.1"
PREVIOUS_VERSION = {owner: "4.2.0" for owner in SIBLINGS}
# Decorative typography only; Chinese punctuation, emoji and native rich text remain valid.
ASCII_TYPOGRAPHY = "—–−‑‐‒→←↔⇒⇔·×÷±≤≥≠≈…‘’“”§•   ​"



def audit_release_version(build, owner, final=False):
    """Permit the explicit previous build only during staged document preparation."""
    version = build.get("version")
    return version == TARGET_VERSION or (not final and version == PREVIOUS_VERSION[owner])


def current_md_entry(value, version):
    match = re.search(r"(?m)^## " + re.escape(version) + r" - [^\n]+\n", value)
    if not match:
        return ""
    tail = value[match.start():]
    next_entry = re.search(r"(?m)^## \d+\.\d+\.\d+\b", tail[match.end() - match.start():])
    return tail[:match.end() - match.start() + next_entry.start()] if next_entry else tail


def current_text_entry(value, version):
    if not value.startswith("v" + version + " - "):
        return ""
    lines = value.splitlines()
    end = next((i for i, line in enumerate(lines[1:], 1)
                if re.match(r"^v?\d+\.\d+\.\d+\s+-", line) and not line.startswith("v" + version + " - ")), len(lines))
    return "\n".join(lines[:end])


def bullets(value):
    return [line for line in value.splitlines() if line.startswith("- ")]


def audit_publication(root, owner):
    root = Path(root)
    errors = []
    def check(ok, msg):
        if not ok:
            errors.append(msg)
    def read(rel):
        p = root / rel
        check(p.is_file(), "Missing publication file: " + rel)
        return p.read_text(encoding="utf-8-sig") if p.is_file() else ""
    readme = read("README.md")
    workshop = read("description_workshop.txt")
    build = dict(line.split(" = ", 1) for line in read("build.txt").splitlines() if " = " in line)
    check("version-v" + build.get("version", "") + "-" in readme, "README badge matches tracked build version")
    check("v" + TARGET_VERSION in readme, "Current release target documented")
    md = current_md_entry(read("CHANGELOG.md"), TARGET_VERSION)
    plain = current_text_entry(read("changelog.txt"), TARGET_VERSION)
    notes = read("RELEASE_NOTES.md")
    check(notes.splitlines() and notes.splitlines()[0].startswith("# ") and " v" + TARGET_VERSION + " - " in notes.splitlines()[0], "Current release notes version")
    note_match = re.search(r"(?ms)^## ✨ What's new\n(.*?)^## 🛠️ Stability", notes)
    check(bool(md and plain and note_match), "Current bilingual changelog and release notes sections")
    if md and plain and note_match:
        check("### 🇨🇳 中文更新日志" in md and "v" + TARGET_VERSION + " - " in plain and "## 🇨🇳 中文更新日志" in note_match.group(1), "Bilingual release sections")
        en, _, zh = md.partition("### 🇨🇳 中文更新日志")
        check(bool(bullets(en)) and len(bullets(en)) == len(bullets(zh)), "Bilingual changelog bullet counts")
        check(bullets(md) == bullets(plain) == bullets(note_match.group(1)), "Current changelog and release-note bullet parity")
        check("not yet released" not in plain and "发行准备" not in plain, "No temporary status in packaged current changelog")
    index = read("docs/releases/README.md")
    previous = PREVIOUS_VERSION[owner]
    check("[Archived notes](v" + previous + ".md)" in index and (root / ("docs/releases/v" + previous + ".md")).is_file(), "Previous release archive")
    check(any(line.startswith("| v" + TARGET_VERSION + " |") and "../../RELEASE_NOTES.md" in line for line in index.splitlines()), "Current release index")
    gallery = re.findall(r'src="docs/screenshots/(screenshot_[^"]+\.png)"', readme)
    selected = re.findall(r'\]\((screenshot_[^)]+\.png)\)', read("docs/screenshots/README.md"))
    check(bool(gallery) and gallery == selected, "Selected screenshot index matches README order")
    check(readme.count('src="docs/assets/collection/background/background.png"') == 1, "Collection background reference")
    check((root / "docs/assets/README.md").is_file(), "Shared artwork index")
    for rel in ("description.txt", "CHANGELOG.md", "changelog.txt", "RELEASE_NOTES.md"):
        text = read(rel)
        check(bool(text.strip()), "Empty publication file: " + rel)
        # Artwork is unchanged in v4.2; the README and exact asset checks cover it.
        # Do not force an unrelated artwork bullet into each release.
    for rel in ("README.md", "description_workshop.txt", "description.txt", "CHANGELOG.md", "changelog.txt", "RELEASE_NOTES.md", "docs/releases/README.md", "docs/screenshots/README.md"):
        path = root / rel
        if not path.is_file():
            if rel.startswith("docs/"):
                continue
            check(False, "Missing typography document: " + rel)
            continue
        raw = path.read_bytes()
        check(not raw.startswith(b"\xef\xbb\xbf"), "UTF-8 without BOM: " + rel)
        value = path.read_text(encoding="utf-8-sig")
        if rel == "CHANGELOG.md":
            value = md
        elif rel == "changelog.txt":
            value = plain
        found = sorted({f"U+{ord(c):04X}" for c in value if c in ASCII_TYPOGRAPHY})
        check(not found, "Non-ASCII decorative typography " + rel + ": " + ", ".join(found))
    # Keep artwork revision details in the gallery that records screenshot provenance.
    gallery_index = read("docs/screenshots/README.md")
    check("Icon v2" in gallery_index and "Icon v3" in gallery_index and
          "docs/screenshots/README.md" in readme, "Linked capture/approved artwork distinction")
    # Check the body separately from the listing title. Both languages must match this mod.
    titles = re.findall(r"(?m)^\[h1\](.*?)\[/h1\]$", workshop)
    display = re.sub(r"\[c/[0-9A-Fa-f]{6}:([^\]]+)\]", r"\1", build.get("displayName", ""))
    check(len(titles) == 2 and titles[1].startswith("🇨🇳 ") and
          titles[0] + " " + titles[1][len("🇨🇳 "):] == display, "Workshop body titles match build.txt")
    check("[url=https://github.com/AnakinHuang/" + owner + "]" in workshop,
          "Workshop link to the owning repository")
    for a, b in re.findall(r'src="([^"]+)"|\]\(([^)]+)\)', readme):
        link = a or b
        if link.startswith(("https://", "http://", "#")):
            continue
        target = link.split("#", 1)[0]
        if target:
            check((root / target).is_file(), "Broken README local file reference: " + target)
    positions = []
    for sibling, (slug, workshop_id) in SIBLINGS.items():
        if sibling == owner:
            continue
        icon = "docs/assets/" + slug + "/icon_small.png"
        rows = [line for line in readme.splitlines() if 'src="' + icon + '"' in line]
        check(len(rows) == 1, "Unique sibling icon: " + sibling)
        if len(rows) == 1:
            line = rows[0]
            check('width="30"' in line and 'height="30"' in line, "Native sibling icon size: " + sibling)
            check("https://github.com/AnakinHuang/" + sibling + ")" in line, "Sibling GitHub link: " + sibling)
            if workshop_id is not None:
                check("id=" + workshop_id + ")" in line, "Sibling Workshop link: " + sibling)
            else:
                check("pending first publication" in line, "Pending sibling identity: " + sibling)
            positions.append(readme.index(line))
        check("https://github.com/AnakinHuang/" + sibling in workshop, "Workshop sibling GitHub link: " + sibling)
        if workshop_id is not None:
            check("id=" + workshop_id + "]" in workshop, "Workshop sibling ID: " + sibling)
    check(positions == sorted(positions) and len(positions) == 4, "Canonical sibling order")
    check("id=" + COLLECTION in readme and "id=" + COLLECTION in workshop, "Collection link")
    path = root / "description_workshop.txt"
    count = max(path.stat().st_size if path.is_file() else 0, len(workshop.replace("\n", "\r\n").encode("utf-8")) + 3)
    check(count < 8000, "Workshop UTF-8 budget: " + str(count))
    tags = []
    balanced = True
    for match in re.finditer(r"\[([^\]]+)\]", workshop):
        token = match.group(1)
        if token == "*":
            if "list" not in tags:
                balanced = False
                break
            continue
        tag_match = re.fullmatch(r"(/?)(h1|h2|b|i|list|hr|url)(?:=([^\]]+))?", token)
        if not tag_match:
            balanced = False
            break
        closing, tag, argument = tag_match.groups()
        if closing:
            if argument is not None or not tags or tags.pop() != tag:
                balanced = False
                break
        else:
            if (tag == "url" and not (argument or "").startswith("https://")) or (tag != "url" and argument is not None):
                balanced = False
                break
            tags.append(tag)
    check(balanced and not tags, "Workshop BBCode tag/list balance")
    feature_lists = re.findall(r"(?s)\[list\](.*?)\[/list\]", workshop)
    counts = [len(re.findall(r"(?m)^\[\*\]", section)) for section in feature_lists]
    check(len(counts) == 2 and counts[0] > 0 and counts[0] == counts[1], "Workshop bilingual feature counts")
    return errors

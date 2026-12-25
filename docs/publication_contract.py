"""Common player-facing publication checks; not build, runtime or platform evidence."""
import re
from pathlib import Path

SIBLINGS = {
    "MovementSpeedLimiter": ("movement_speed_limiter", "3849511589"),
    "LiveModConfig": ("live_mod_config", "3850561384"),
    "OpacityTransparencyController": ("opacity_transparency_controller", "3850014669"),
    "SummonBuffManager": ("summon_buff_manager", "3854022157"),
    "EquipmentVanitySwitch": ("equipment_vanity_switch", "3854015368"),
    "ProjectZenith": ("project_zenith", "3860534726"),
}
COLLECTION = "3850056975"
# Releases are independent. Updating one mod never advances its siblings.
VERSIONS = {
    "MovementSpeedLimiter": ("5.0.2", "5.1.0"),
    "LiveModConfig": ("5.0.2", "5.1.0"),
    "OpacityTransparencyController": ("5.0.2", "5.1.0"),
    "SummonBuffManager": ("5.0.2", "5.1.0"),
    "EquipmentVanitySwitch": ("5.0.2", "5.1.0"),
}
PREVIOUS_VERSION = {owner: pair[0] for owner, pair in VERSIONS.items()}


def target_version(owner):
    return VERSIONS[owner][1]


# Decorative typography only; Chinese punctuation, emoji and native rich text remain valid.
ASCII_TYPOGRAPHY = "—–−‑‐‒→←↔⇒⇔·×÷±≤≥≠≈…‘’“”§•   ​"



def audit_release_version(build, owner, final=False):
    """Permit the explicit previous build only during staged document preparation."""
    version = build.get("version")
    return version == target_version(owner) or (not final and version == PREVIOUS_VERSION[owner])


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
    check("v" + target_version(owner) in readme, "Current release target documented")
    if target_version(owner).startswith("5."):
        catalog = read("docs/api_statistics_v2.md")
        counts = {"MSL": 81, "LMC": 24, "OTC": 46, "SBM": 15, "EVS": 47}
        total = sum(counts.values())
        check(all(catalog.count(f"| {name} | {size} |") == 1 for name, size in counts.items())
              and f"{total} entries" in catalog and f"{total} 项" in catalog,
              "v5 bilingual statistics catalog and row counts")
    md = current_md_entry(read("CHANGELOG.md"), target_version(owner))
    plain = current_text_entry(read("changelog.txt"), target_version(owner))
    notes = read("RELEASE_NOTES.md")
    check(notes.splitlines() and notes.splitlines()[0].startswith("# ") and " v" + target_version(owner) + " - " in notes.splitlines()[0], "Current release notes version")
    note_match = re.search(r"(?ms)^## ✨ What's new\n(.*?)^## 🛠️ Stability", notes)
    check(bool(md and plain and note_match), "Current bilingual changelog and release notes sections")
    if md and plain and note_match:
        check("### 🇨🇳 中文更新日志" in md and "v" + target_version(owner) + " - " in plain and "## 🇨🇳 中文更新日志" in note_match.group(1), "Bilingual release sections")
        en, _, zh = md.partition("### 🇨🇳 中文更新日志")
        check(bool(bullets(en)) and len(bullets(en)) == len(bullets(zh)), "Bilingual changelog bullet counts")
        check(bullets(md) == bullets(plain) == bullets(note_match.group(1)), "Current changelog and release-note bullet parity")
        check("not yet released" not in plain and "发行准备" not in plain, "No temporary status in packaged current changelog")
    index = read("docs/releases/README.md")
    for local in re.findall(r"\]\(([^)#]+)\)", index):
        if "://" not in local:
            check((root / "docs/releases" / local).is_file(), "Broken release index link: " + local)
    previous = PREVIOUS_VERSION[owner]
    check("[Archived notes](v" + previous + ".md)" in index and (root / ("docs/releases/v" + previous + ".md")).is_file(), "Previous release archive")
    check(any(line.startswith("| v" + target_version(owner) + " |") and "../../RELEASE_NOTES.md" in line for line in index.splitlines()), "Current release index")
    screenshots = root / "docs/screenshots"
    gallery = re.findall(r'src="docs/screenshots/v5/(screenshot_[^"]+[.]png)"', readme)
    selected = re.findall(r'\]\(v5/(screenshot_[^)]+[.]png)\)', read("docs/screenshots/README.md"))
    check("HUGE UPDATE!" in readme and "docs/screenshots/v4/README.md" in readme,
          "Versioned gallery and archive links")
    check("[Archived notes](v" + previous + ".md)" in index, "Archive the preceding release")
    try:
        import json
        import hashlib
        import xml.etree.ElementTree as ET
        manifest = json.loads(read("docs/screenshots/manifest.json"))
        check(gallery and gallery == manifest["selected"] and selected == manifest["order"],
              "Featured images and gallery order")
        check(len(set(selected)) == len(selected) and set(gallery) <= set(selected) and
              selected == [stem + lang + ".png" for stem in
                           [n[:-6] for n in selected[::2]] for lang in ("en", "zh")],
              "Unique English and Chinese screenshot pairs")
        found = {p.relative_to(screenshots).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
                 for p in screenshots.rglob("*") if p.suffix in {".png", ".jpg", ".svg"}}
        check(found == manifest["sha256"], "Original archive and v5 image hashes")
        check({"v5/" + f for f in selected} == {p for p in found if p.startswith("v5/") and p.endswith(".png")},
              "Gallery lists every v5 capture")
        check(len({found["v5/" + f] for f in selected}) == len(selected), "No duplicate v5 crops")
        for f in selected:
            with (screenshots / "v5" / f).open("rb") as image:
                check(image.read(8) == bytes.fromhex("89504e470d0a1a0a"), "PNG format " + f)
        for mode in ("light", "dark"):
            banner = ET.parse(screenshots / "v5/update" / (mode + ".svg")).getroot()
            check("v" + target_version(owner) in banner.get("aria-label", ""), "Bilingual gallery banner")
        check((screenshots / "v4/README.md").is_file(), "Historical screenshot index")
    except (KeyError, ValueError, TypeError, OSError, ET.ParseError) as exc:
        check(False, "Invalid gallery or manifest: " + str(exc))
    for rel, stem in (("README.md", "docs/assets/collection/background"),
                      ("docs/collection.md", "assets/collection/background"),
                      ("docs/compatibility.md", "assets/collection/background"),
                      ("docs/artwork.md", "assets/collection/background"),
                      ("docs/artwork.md", "assets/collection/cover"),
                      ("docs/assets/README.md", "collection/cover")):
        picture = (f'<picture><source media="(prefers-reduced-motion: reduce)" srcset="{stem}.png">'
                   f'<img src="{stem}.gif"')
        check(read(rel).count(picture) == 1, "Collection motion and still in " + rel)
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
    for a, b, c in re.findall(r'(?:src|srcset)="([^"]+)"|href="([^"]+)"|\]\(([^)]+)\)', readme):
        link = a or b or c
        if link.startswith(("https://", "http://", "#")):
            continue
        target = link.split("#", 1)[0]
        if target:
            check((root / target).is_file(), "Broken README local file reference: " + target)
    positions = []
    for sibling, (slug, workshop_id) in SIBLINGS.items():
        if sibling == owner:
            continue
        icon = "docs/assets/" + slug + "/icon/small." + ("gif" if sibling == "ProjectZenith" else "png")
        # The series list now uses multi-line HTML; keep support for the
        # older one-line Markdown list without weakening identity checks.
        items = re.findall(r"(?s)<li\b[^>]*>.*?</li>", readme)
        rows = [item for item in items if 'src="' + icon + '"' in item]
        if not rows:
            rows = [line for line in readme.splitlines() if 'src="' + icon + '"' in line]
        check(len(rows) == 1 and readme.count('src="' + icon + '"') == 1, "Unique sibling icon: " + sibling)
        if len(rows) == 1:
            line = rows[0]
            image = re.search(r'<img\b[^>]*src="' + re.escape(icon) + r'"[^>]*>', line)
            check(image is not None and 'width="30"' in image.group(0) and 'height="30"' in image.group(0),
                  "Native sibling icon size: " + sibling)
            urls = re.findall(r'href="([^"]+)"|\]\(([^)]+)\)', line)
            links = {a or b for a, b in urls}
            check("https://github.com/AnakinHuang/" + sibling in links, "Sibling GitHub link: " + sibling)
            check("https://steamcommunity.com/sharedfiles/filedetails/?id=" + workshop_id in links,
                  "Sibling Workshop link: " + sibling)
            if sibling == "ProjectZenith":
                check("Optional endgame" in line and "可选毕业装备" in line and
                      "https://github.com/AnakinHuang/ProjectZenith/blob/main/docs/actions.md" in links,
                      "Optional source and gameplay links: " + sibling)
                check('media="(prefers-reduced-motion: reduce)" srcset="docs/assets/project_zenith/icon/small.png"' in line
                      and all(f'srcset="docs/assets/project_zenith/title/{mode}.svg"' in line
                              for mode in ("light", "dark"))
                      and 'src="docs/assets/project_zenith/title/light.svg" width="182"' in line,
                      "PZ static fallback and native-size series title")
                for theme in ("light", "dark"):
                    path = root / "docs/assets/project_zenith/slogan" / (theme + ".svg")
                    check(audit_pixel_slogan(path, "Your journey. Your control."), "PZ series slogan: " + theme)
            positions.append(readme.index(line))
        check("https://github.com/AnakinHuang/" + sibling in workshop, "Workshop sibling GitHub link: " + sibling)
        if workshop_id is not None:
            check("id=" + workshop_id + "]" in workshop, "Workshop sibling ID: " + sibling)
    check(positions == sorted(positions) and len(positions) == len(SIBLINGS) - 1, "Canonical sibling order")
    check("id=" + COLLECTION in readme and "id=" + COLLECTION in workshop, "Collection link")
    directory = read("docs/collection.md")
    for page, label in ((directory, "collection guide"), (notes, "release notes"),
                        (read("description.txt"), "mod description"), (workshop, "Workshop description")):
        check("https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726" in page, "Project Zenith link in " + label)
    check("](docs/collection.md)" in readme and "Five QoL tools" in readme and
          all("https://github.com/AnakinHuang/" + name + ")" in directory for name in SIBLINGS),
          "Bilingual directory for all six mods")
    cover = re.search(r'<img\b[^>]*src="icon_workshop\.png"[^>]*>', readme)
    check('src="icon.png" width="80" height="80"' in readme and cover and
          'width="360"' in cover[0] and 'height=' not in cover[0], "Responsive series header")
    path = root / "description_workshop.txt"
    count = max(path.stat().st_size if path.is_file() else 0, len(workshop.replace("\n", "\r\n").encode("utf-8")) + 3)
    check(count < 8000, f"Workshop UTF-8 budget with CRLF and BOM: {count}/8000")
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
    check(md and read("CHANGELOG.md").split("## ", 1)[-1].startswith(target_version(owner) + " - "),
          "Release must lead the Markdown changelog")
    title = notes.splitlines()[0].partition(" v")[2] if notes else ""
    check(bool(title) and md.startswith("## " + title + "\n") and plain.startswith("v" + title + "\n"),
          "Current release titles match in both changelogs")
    if owner in ("EquipmentVanitySwitch", "OpacityTransparencyController"):
        check("0-200%" in readme and readme.count("65%") >= 2 and
              all(word in text for text in (readme, workshop, read("docs/releases/v4.3.1.md"))
                  for word in ("65%", "0%", "Vortex", "Shroomite", "星璇", "蘑菇", "outline", "描边")),
              "Character visibility, armor stealth and outline in both languages")
        plain_history = read("changelog.txt")
        preview_docs = (current_md_entry(read("CHANGELOG.md"), "4.3.2"),
                        current_text_entry(plain_history[plain_history.find("v4.3.2 - "):], "4.3.2"),
                        read("docs/releases/v4.3.2.md"))
        for text in (readme, workshop, *preview_docs, read("description.txt")):
            check("character list" in text.lower() and "选角色" in text,
                  "Character selection preview in both languages")
        if owner == "EquipmentVanitySwitch":
            check(all(word in text for text in (current_md_entry(read("CHANGELOG.md"), "4.3.3"),
                                   current_text_entry(plain_history[plain_history.find("v4.3.3 - "):], "4.3.3"),
                                   read("docs/releases/v4.3.3.md"), read("docs/compatibility.md"))
                      for word in ("Multiple Armor Sets Framework", "1.2.1", "Antisocial", "1.7", "时装")),
                  "EVS vanity set compatibility and provider versions")
            check(all(word in text for text in (md, plain, notes, read("docs/compatibility.md"))
                      for word in ("Super Armor Pocket", "超级盔甲袋", "额外盔甲栏", "TerraPlayerBot", "AccBag", "Armor Pockets", "More Armor Slots")),
                  "EVS armor storage and multiplayer compatibility")
            for text, ordered in ((readme, ("**Armor visibility**", "**Vanity visibility**", "**Vanity armor**", "**See yourself while invisible**")),
                                  (readme, ("**盔甲显示开关**", "**时装显示开关**", "**时装栏里的盔甲**", "**隐身时")),
                                  (workshop, ("Hide your armor.", "Toggle vanity gear too.", "Wear two armor sets.", "See yourself while invisible.")),
                                  (workshop, ("盔甲分开显示", "时装也有开关", "两套盔甲都能生效", "隐身时也能看见自己"))):
                indices = [text.find(label) for label in ordered]
                check(min(indices) >= 0 and indices == sorted(indices), "Visibility controls lead the feature list")
        check(all(word in text for text in (readme, *preview_docs) for word in ("EVS", "OTC")),
              "Document the optional EVS/OTC combination")
        check(all(x in readme for x in ("Use OTC character settings", "优先使用 OTC 的人物设置")),
              "Character source choice in both languages")
        if owner == "OpacityTransparencyController":
            check(all("custom" in text.lower() and "自定义弹幕" in text
                      for text in (readme, workshop, md, plain, notes, read("description.txt"))),
                  "Custom projectile group in both languages")
            check(all("46 stats" in text and "46 项统计" in text
                      for text in (readme, workshop, read("description.txt"))),
                  "Public statistics counts")
            check(all(x in readme for x in ("55%", "20-100%", "20 values", "20 项", "19 drawing categories", "19 项绘制分类")),
                  "Portrait defaults and sync scope remain distinct from character opacity")
        halves = readme.split("## 🇨🇳 简体中文")
        expected = (("💡", "✨", "🎮", "🛠️"),) * 2
        headings = tuple(tuple(re.findall(r"(?m)^### (\S+) ", half.split("## 📸")[0])) for half in halves)
        check(headings == expected, "Parallel English and Chinese README chapters")
        check("outline" in read("description.txt") and "描边" in read("description.txt"),
              "In-game outline description in both languages")
    check_player_links(owner, read, readme, workshop, check)
    errors.extend(audit_compatibility_artwork(root, owner))
    errors.extend(audit_artwork_inventory(root))
    errors.extend(audit_license_scope(root))
    return errors


# Shared player guide and visible pixel slogan checks.
COMPATIBILITY_REL = "docs/compatibility.md"
ARTWORK_REL = "docs/artwork.md"
GUIDE_RELS = (COMPATIBILITY_REL, ARTWORK_REL)
SLOGANS = {
    "MovementSpeedLimiter": ("Your speed. Your control.", "你的速度，由你掌控。"),
    "LiveModConfig": ("Your mods. Your control.", "你的模组，由你掌控。"),
    "OpacityTransparencyController": ("Your effects. Your control.", "你的特效，由你掌控。"),
    "EquipmentVanitySwitch": ("Your gear. Your control.", "你的装备，由你掌控。"),
    "SummonBuffManager": ("Your summons. Your buffs. Your control.", "你的召唤物，你的 Buff，由你掌控。"),
}
# The original 5x7 glyph cells, not a substitute font. A follows the same grid.
PIXEL_GLYPHS = {
    "A": ".###./#...#/#...#/#####/#...#/#...#/#...#",
    "B": "####./#...#/#...#/####./#...#/#...#/####.",
    "C": ".###./#...#/#..../#..../#..../#...#/.###.",
    "D": "####./#...#/#...#/#...#/#...#/#...#/####.",
    "E": "#####/#..../#..../####./#..../#..../#####",
    "F": "#####/#..../#..../####./#..../#..../#....",
    "G": ".###./#...#/#..../#.###/#...#/#...#/.###.",
    "J": "..###/....#/....#/....#/....#/#...#/.###.",
    "L": "#..../#..../#..../#..../#..../#..../#####",
    "M": "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#",
    "N": "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#",
    "O": ".###./#...#/#...#/#...#/#...#/#...#/.###.",
    "P": "####./#...#/#...#/####./#..../#..../#....",
    "R": "####./#...#/#...#/####./#.#../#..#./#...#",
    "S": ".####/#..../#..../.###./....#/....#/####.",
    "T": "#####/..#../..#../..#../..#../..#../..#..",
    "U": "#...#/#...#/#...#/#...#/#...#/#...#/.###.",
    "Y": "#...#/#...#/.#.#./..#../..#../..#../..#..",
    ".": "...../...../...../...../...../..##./..##.",
    " ": "...../...../...../...../...../...../.....",
}

def slogan_pixels(value):
    return {(3 + i * 6 + x, 3 + y)
            for i, ch in enumerate(value.upper())
            for y, row in enumerate(PIXEL_GLYPHS[ch].split("/"))
            for x, pixel in enumerate(row) if pixel == "#"}


def audit_pixel_slogan(path, slogan):
    import xml.etree.ElementTree as ET
    ns = "{http://www.w3.org/2000/svg}"
    try:
        root = ET.fromstring(path.read_bytes())
        width = 6 * len(slogan) + 5
        if (root.tag != ns + "svg" or root.get("aria-label") != slogan or
                root.findtext(ns + "title") != slogan or root.get("width") != str(width * 2) or
                root.get("height") != "28" or root.get("viewBox") != f"0 0 {width} 14"):
            return False
        paths = [p.get("d", "") for p in root.iter(ns + "path")]
        if len(paths) != 4:
            return False
        pixels = []
        for d in paths:
            parts = re.findall(r"M(\d+) (\d+)h1v1h-1z", d)
            if not parts or re.sub(r"M\d+ \d+h1v1h-1z", "", d):
                return False
            cells = {(int(x), int(y)) for x, y in parts}
            if len(cells) != len(parts):
                return False
            pixels.append(cells)
        first = slogan.rsplit(" Your control.", 1)[0]
        expected = slogan_pixels(slogan)
        accent = slogan_pixels(first)
        return pixels[0] == pixels[2] == accent and pixels[1] == pixels[3] == expected - accent
    except (OSError, ET.ParseError, KeyError, ValueError):
        return False


def audit_compatibility_artwork(root, owner):
    errors = []
    def check(ok, msg):
        if not ok:
            errors.append(msg)
    def read(rel):
        path = root / rel
        check(path.is_file(), "Missing guide/slogan file: " + rel)
        return path.read_text(encoding="utf-8-sig") if path.is_file() else ""
    guide = read(COMPATIBILITY_REL)
    artwork = read(ARTWORK_REL)
    check("](artwork.md)" in guide and "](compatibility.md)" in artwork,
          "Independent guides cross-link")
    check("## 🛡️ SBM HUD whitelist" in guide and "## 🛡️ SBM HUD whitelist" not in artwork,
          "HUD whitelist belongs to compatibility guide")
    check("assets/collection/cover.png" in artwork and "assets/collection/cover.png" not in guide,
          "Collection cover belongs to artwork guide")
    # Content is pinned by the release commit; packaging compares both pages across repositories.
    for rel, value in ((COMPATIBILITY_REL, guide), (ARTWORK_REL, artwork),
                       ("docs/compatibility_and_artwork.md", read("docs/compatibility_and_artwork.md")),
                       ("docs/assets/README.md", read("docs/assets/README.md"))):
        for a, b, c in re.findall(r'src="([^"]+)"|href="([^"]+)"|\]\(([^)]+)\)', value):
            link = a or b or c
            if link.startswith(("http://", "https://")):
                continue
            if link.startswith("#"):
                check('id="' + link[1:] + '"' in value, "Missing guide anchor: " + link)
                continue
            target = (root / rel).parent / link.split("#", 1)[0]
            check(target.exists(), "Broken guide/artwork local link: " + rel + " -> " + link)
    ids = re.findall(r"(?m)^\| \d+ \| \[[^\n]+?\]\(https://steamcommunity\.com/sharedfiles/filedetails/\?id=(\d+)\) \| (\d+) \|$", guide)
    new_ids = {"2567580488", "2782337219", "2906451681", "2982372319", "3044249615", "3055383223", "3449149200", "3449158983"}
    ordered_ids = [a for a, b in ids]
    check(len(ids) == 118 and len(set(ordered_ids)) == 118 and all(a == b for a, b in ids)
          and ordered_ids == sorted(ordered_ids),
          "Complete linked HUD whitelist (118 unique sorted IDs)")
    check(ordered_ids.count(SIBLINGS["ProjectZenith"][1]) == 1 and
          "[Project Zenith 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726) | 3860534726 |" in guide,
          "Project Zenith Workshop identity on the HUD list")
    check(new_ids.issubset(set(ordered_ids)), "All eight newly reviewed Workshop IDs are listed")
    if owner == "SummonBuffManager":
        source = read("Common/Hud/NativeCompactPolicy.cs")
        catalog = source.partition("internal const string TrustedCatalog =")[2].partition("internal const string TrustedCatalogCommand")[0]
        runtime = re.findall(r'"• [^\n"]+? \((\d+)(?:\|[^)]*)?\)(?:\\n)?"', catalog)
        check([a for a, b in ids] == runtime, "Public whitelist matches runtime catalog order and IDs")
    slug = SIBLINGS[owner][0]
    slogan, zh = SLOGANS[owner]
    readme = read("README.md")
    workshop = read("description_workshop.txt")
    notes = read("RELEASE_NOTES.md")
    description = read("description.txt")
    urls = ["https://github.com/AnakinHuang/" + owner + "/blob/main/" + rel for rel in GUIDE_RELS]
    home = "https://github.com/AnakinHuang/" + owner
    hub = f"[url={home}]GitHub - Guides & Feedback / 指南与反馈[/url]"
    check(workshop.count(hub) == 1 and "Project Links / 项目链接" not in workshop and
          home + "/issues" in readme, "Workshop links to the repository with guides and feedback")
    for rel, url in zip(GUIDE_RELS, urls):
        check("](" + rel + ")" in readme, "README guide link: " + rel)
        check("[url=" + url + "]" not in workshop, "Workshop uses the repository link for " + rel)
        check("](" + url + ")" in notes and
              "](" + url + ")" in current_md_entry(read("CHANGELOG.md"), target_version(owner)) and
              url in current_text_entry(read("changelog.txt"), target_version(owner)),
              "Current release notes and both changelogs link to: " + rel)
    check('alt="' + slogan + '"' in readme and "**" + zh + "**" in readme,
          "README slogan and Chinese text")
    check("[b]" + slogan + "[/b]" in workshop and "[b]" + zh + "[/b]" in workshop and
          "**" + slogan + "**" in notes and slogan in description.splitlines() and zh in description.splitlines(),
          "Current slogan matches Workshop, in-game description and release notes")
    for theme in ("dark", "light"):
        rel = "docs/assets/" + slug + "/slogan/" + theme + ".svg"
        check(rel in readme and audit_pixel_slogan(root / rel, slogan),
              "Visible pixel slogan matches text: " + theme)
    if owner in ("MovementSpeedLimiter", "OpacityTransparencyController"):
        if owner == "OpacityTransparencyController":
            rel = "docs/releases/collection_description_v" + target_version(owner) + ".txt"
        else:
            rel = "docs/releases/collection_description.txt"
        collection = read(rel)
        check(all(word in collection for word in ("118 entries", "118 项", "EVS", "OTC", "outline", "描边")),
              "Collection covers HUD scope and character settings")
        check_collection_links(collection, check)
        # Both mirrors point readers to the same two collection guides.
        collection_urls = ["https://github.com/AnakinHuang/OpacityTransparencyController/blob/main/" + rel
                           for rel in GUIDE_RELS]
        check(all("[url=" + url + "]" in collection for url in collection_urls), "Collection links to both guides")
        budget = len(collection.replace("\n", "\r\n").encode("utf-8-sig"))
        check(budget < 8000, f"Collection UTF-8 budget with CRLF and BOM: {budget}/8000")
        tags = []
        balanced = True
        for token in re.findall(r"\[([^\]]+)\]", collection):
            if token == "*":
                if "list" not in tags:
                    balanced = False
                    break
                continue
            match = re.fullmatch(r"(/?)(h1|h2|b|i|list|hr|url)(?:=([^\]]+))?", token)
            if not match:
                balanced = False
                break
            close, tag, arg = match.groups()
            if close:
                if arg is not None or not tags or tags.pop() != tag:
                    balanced = False
                    break
            else:
                if (tag == "url" and not (arg or "").startswith("https://")) or (tag != "url" and arg is not None):
                    balanced = False
                    break
                tags.append(tag)
        check(balanced and not tags, "Collection BBCode balance")
        counts = [len(re.findall(r"(?m)^\[\*\]", s)) for s in re.findall(r"(?s)\[list\](.*?)\[/list\]", collection)]
        check(counts == [len(SIBLINGS)] * 2 and all("id=" + wid + "]" in collection
              for _, wid in SIBLINGS.values() if wid), "Bilingual collection membership")
    return errors


# Compare the controls named in the instructions with their visible in-game text.
# These are the specific short labels used in the getting-started steps.
CONTROL_LABELS = {
    "MovementSpeedLimiter": ("Server.Label", "Local.Label"),
    "LiveModConfig": ("RestoreDefaults", "ConfirmDefaultsButton", "ShowOwnSettings.Label"),
    "OpacityTransparencyController": ("OpacityConfig.DisplayName",),
    "SummonBuffManager": ("BuffCapacityConfig.DisplayName",),
    "EquipmentVanitySwitch": ("EnableFunctionalVanity.Label",),
}


MOD_TITLES = {
    "MovementSpeedLimiter": ("Movement Speed Limiter", "移动速度限制器", "MSL"),
    "LiveModConfig": ("Live Mod Config", "模组实时配置器", "LMC"),
    "OpacityTransparencyController": ("Opacity & Transparency Controller", "透明度控制器", "OTC"),
    "SummonBuffManager": ("Summon & Buff Manager", "召唤与Buff管理器", "SBM"),
    "EquipmentVanitySwitch": ("Equipment & Vanity Switch", "装备与时装切换器", "EVS"),
    "ProjectZenith": ("Project Zenith", "天顶计划", "PZ"),
}


def check_player_links(owner, read, readme, workshop, check):
    internal = "ProjectileEffectOpacity" if owner == "OpacityTransparencyController" else owner
    for culture in ("en-US", "zh-Hans"):
        text = read(f"Localization/Config/{culture}_Mods.{internal}.hjson")
        for key in CONTROL_LABELS[owner]:
            path = key.split(".")
            pattern = r"^[ \t]*" + r":[ \t]*\{\n[ \t]*".join(path) + r":[ \t]*(.+)$"
            matches = re.findall(pattern, text, re.M)
            label = re.sub(r"\[c/[0-9a-fA-F]{6}:([^\]]+)\]", r"\1", matches[0].strip().strip('"')) if len(matches) == 1 else ""
            check(bool(label) and label in readme, f"README control: {culture} {key} {label}")
            if key != "ShowOwnSettings.Label":
                check(bool(label) and label in workshop, f"Workshop control: {culture} {key} {label}")

    # Matching the set of IDs alone cannot catch two swapped links.
    for sibling, (_, item) in SIBLINGS.items():
        if sibling == owner:
            continue
        rows = [line for line in workshop.splitlines() if f"[url=https://github.com/AnakinHuang/{sibling}]" in line]
        en, zh, _ = MOD_TITLES[sibling]
        check(len(rows) == 1 and workshop_ids(rows[0]) == [item] and
              f"?id={item}]{en} {zh}[/url]" in rows[0], "Workshop link pair: " + sibling)


def workshop_ids(text):
    return re.findall(r"\[url=https://steamcommunity\.com/sharedfiles/filedetails/\?id=(\d+)\]", text)


def check_collection_links(collection, check):
    lists = re.findall(r"(?s)\[list\](.*?)\[/list\]", collection)
    check(len(lists) == 2, "Expected two collection lists")
    for language, section in enumerate(lists[:2]):
        entries = re.split(r"(?m)^\[\*\]", section)[1:]
        check(len(entries) == len(SIBLINGS), "Expected one entry per mod")
        for entry, (mod, (_, item)) in zip(entries, SIBLINGS.items()):
            title, key = MOD_TITLES[mod][language], MOD_TITLES[mod][2]
            check(entry.startswith(f"[b]{title} ({key})[/b]") and workshop_ids(entry) == ([item] if item else []) and
                  f"[url=https://github.com/AnakinHuang/{mod}]" in entry,
                  "Collection title, Workshop ID and source: " + mod)


# The approved artwork inventory is independent of game/package assets.
ARTWORK_MANIFEST_SHA256 = "204a691e99c350819ed0fe8c986e06c30d021cd5f4e8acefbed73689bab72f78"

def audit_artwork_inventory(root):
    import hashlib
    import json
    import xml.etree.ElementTree as ET
    directory = Path(root) / "docs/assets"
    manifest = directory / "manifest.json"
    try:
        raw = manifest.read_bytes()
        if hashlib.sha256(raw).hexdigest() != ARTWORK_MANIFEST_SHA256:
            return ["Artwork manifest SHA256 differs from the approved inventory"]
        expected = json.loads(raw)["files"]
        actual = {p.relative_to(directory).as_posix() for p in directory.rglob("*")
                  if p.is_file() and p.relative_to(directory).parts[0] != "hud"
                  and p.relative_to(directory).as_posix() not in ("README.md", "manifest.json", ".gitattributes")}
        errors = []
        if actual != set(expected):
            errors.append("Artwork inventory difference: " + repr(sorted(actual ^ set(expected))))
        for rel, digest in expected.items():
            p = directory / rel
            if not p.is_file() or hashlib.sha256(p.read_bytes()).hexdigest() != digest:
                errors.append("Artwork bytes differ: " + rel)
            elif p.suffix == ".svg":
                try:
                    ET.fromstring(p.read_bytes())
                except ET.ParseError:
                    errors.append("Invalid SVG: " + rel)
        return errors
    except (OSError, ValueError, KeyError) as exc:
        return ["Artwork manifest unavailable: " + str(exc)]


def audit_license_scope(root):
    """Check publication links and the separate licensing scope, not legal ownership."""
    errors = []
    files = {
        "README.md": "ARTWORK_LICENSE.md",
        "docs/artwork.md": "../ARTWORK_LICENSE.md",
        "docs/assets/README.md": "../../ARTWORK_LICENSE.md",
        "LICENSE": "ARTWORK_LICENSE.md",
        "ARTWORK_LICENSE.md": "THIRD_PARTY_NOTICES.md",
        "THIRD_PARTY_NOTICES.md": "ARTWORK_LICENSE.md",
        "docs/development_standard.md": "ARTWORK_LICENSE.md",
    }
    for rel, token in files.items():
        p = root / rel
        if not p.is_file() or token not in p.read_text(encoding="utf-8-sig"):
            errors.append("Missing license scope or policy reference: " + rel)
    p = root / "ARTWORK_LICENSE.md"
    if p.is_file():
        text = p.read_text(encoding="utf-8-sig")
        for token in ("MIT Code + Reserved Artwork + Reserved Branding", "does not revoke or narrow rights", "third-party material", "monetized streams"):
            if token not in text:
                errors.append("Missing licensing policy provision: " + token)
    return errors

"""Common IV.2 player-facing publication checks; not build or runtime evidence."""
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
# Decorative typography only; Chinese punctuation, emoji and native rich text remain valid.
ASCII_TYPOGRAPHY = "—–−‑‐‒→←↔⇒⇔·×÷±≤≥≠≈…‘’“”§•   ​"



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
    for rel in ("description.txt", "CHANGELOG.md", "changelog.txt", "RELEASE_NOTES.md"):
        text = read(rel)
        check(bool(text.strip()), "Empty publication file: " + rel)
        if rel != "description.txt":
            # Only the current entry, not historical material.
            check("Icon v3" in text[:3500] and "Icon v2" not in text[:text.find("Icon v3")],
                  "Current artwork terminology: " + rel)
    for rel in ("README.md", "description_workshop.txt", "description.txt", "CHANGELOG.md", "changelog.txt", "RELEASE_NOTES.md", "docs/releases/README.md", "docs/screenshots/README.md"):
        path = root / rel
        if not path.is_file():
            if rel.startswith("docs/"):
                continue
            check(False, "Missing typography document: " + rel)
            continue
        value = path.read_text(encoding="utf-8-sig")
        found = sorted({f"U+{ord(c):04X}" for c in value if c in ASCII_TYPOGRAPHY})
        check(not found, "Non-ASCII decorative typography " + rel + ": " + ", ".join(found))
    check("Icon v2" in readme and "Icon v3" in readme, "Capture/approved artwork distinction")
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
    for match in re.finditer(r"\[(/?)(h1|h2|b|i|list|hr|url)(?:=[^\]]+)?\]", workshop):
        closing, tag = match.groups()
        if closing:
            if not tags or tags.pop() != tag:
                balanced = False
                break
        else:
            tags.append(tag)
    check(balanced and not tags, "Workshop BBCode tag balance")
    return errors

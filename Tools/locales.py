"""Export the English source table or check a UTF-8 translation before a player build."""
import argparse
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "Assets/Cyber"
LITERAL = re.compile(r'"(?:\\.|[^"\\\n])*"')
FIELD = re.compile(r"\{\d+(?::0+)?\}")
CONTENT = {
    "jobs": "id ability brief", "products": "name kind note slot",
    "effects": "id stat", "beasts": "name intro phase warning", "areas": "id name",
    "sites": "name text errand thanks reaction exchange reflection response", "quests": "hint",
}
# Exclude asset IDs, internal screen routes and command constants.
INTERNAL = set("CYBER_CAPTURE Cyber Slots Pictures Notice Packs Menu Create HUD Guide Result Target Panel1Stroke GlowingLineThin BasicPanelGradient ArrowRight02 DogTag Backpack Tiles Chat Eye Compass SignalFull BottomLine Heart Bolt Shield HealthKit Cart Bill Chest MapMarker WarningTriangle Warning02 Crosshair Air ArrowDown02 ArrowUp02 NESW FWD BACK SolCity Hit Impacts Pistol Rifle Loot Streaks Trace".split())
INTERNAL.update(["L 90", "R 90", "Facing ", "Allocate all points.",
                 "Terms of Survival {DateTime.Now:yyyy-MM-dd HH-mm-ss.fff}.png", "Incompatible save or missing pack.", "Impact trails", "Target marker", "LocalArt/Portal/ArrowDown"])


def sources():
    yield from ("buy", "sell", "N", "E", "S", "W", "H", "$", "!", "+", "-")
    resources = ROOT / "Resources"
    for path in [resources / "base.json", *(resources / "Packs").rglob("*.json")]:
        data = json.loads(path.read_text(encoding="utf-8"))
        for collection, fields in CONTENT.items():
            for row in data[collection]:
                for key in fields.split():
                    yield row.get(key)
                for choice in row.get("choices", []):
                    for key in ("label", "reply", "fail", "check"):
                        yield choice.get(key)
    for folder, files in [("Runtime", "Shell FrontDoor Settings Credits Feedback SaveSlots Screenshots Hud Deck CombatDeck PartyScreens CrewScreens BattleFx LootScreen Inspect Journal Orientation"),
                          ("Rules", "Benefits Game Combat Crew State Salvage")]:
        for name in files.split():
            code = (ROOT / folder / (name + ".cs")).read_text(encoding="utf-8")
            for literal in LITERAL.findall(code):
                word = json.loads(literal)
                if "{0" in word or (word[:1].isupper() and "_" not in word and word not in INTERNAL):
                    yield word
    for name in ("Street", "StreetLife", "HollowMile", "SewerDetails", "District"):
        for line in (ROOT / "Runtime" / (name + ".cs")).read_text(encoding="utf-8").splitlines():
            if re.search(r'kit.Sign\(|Marquee\(|Signboard\(|return "', line):
                for literal in LITERAL.findall(line):
                    if not literal.startswith('"#'):
                        yield json.loads(literal)


def check(path, keys):
    seen, translated, errors = set(), set(), []
    for number, row in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
        if not row:
            continue
        cells = row.split("\t")
        if len(cells) != 2:
            errors.append(f"{number}: expected two tab-separated columns")
            continue
        key, value = cells
        if key in seen:
            errors.append(f"{number}: duplicate {key}")
        seen.add(key)
        if key in ("@font", "@name"):
            continue
        if key not in keys:
            errors.append(f"{number}: unknown source {key}")
        if value:
            translated.add(key)
            if (sorted(FIELD.findall(key)) != sorted(FIELD.findall(value))
                    or re.search("[{}]", FIELD.sub("", value))):
                errors.append(f"{number}: invalid placeholders for {key}")
    if errors:
        raise SystemExit("\n".join(errors))
    print(f"{len(translated)} populated, {len(keys - translated)} English fallbacks")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", type=Path)
    args = parser.parse_args()
    keys = {s.replace("\n", "\\n") for s in sources() if s}
    if args.check:
        check(args.check, keys)
    else:
        print("@name\t\n@font\t")
        for key in sorted(keys):
            print(key + "\t")

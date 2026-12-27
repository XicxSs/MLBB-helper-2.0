#!/usr/bin/env python3
"""Check the bundled offline catalogue and its image assets before packaging."""

import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CATALOG_PATH = ROOT / "Resources/Raw/heroes.json"
IMAGE_DIR = ROOT / "Resources/Images"
DATA_SERVICE_PATH = ROOT / "Services/DataService.cs"
LOCALIZATION_PATH = ROOT / "Services/GameLocalization.cs"
SEED_BUILDER_PATH = ROOT / "tools/build_seed_data.py"
VALID_LANES = {"Exp", "Gold", "Jungle", "Mid", "Roam"}
EXPECTED_RUSSIAN_NAMES = {
    "jawhead": "Кусака",
    "sun": "Сан",
    "yu-zhong": "Чонг",
    "suyou": "Су Е",
}


def main() -> None:
    data = json.loads(CATALOG_PATH.read_text(encoding="utf-8"))
    heroes = data.get("Heroes", [])
    if len(heroes) < 100:
        raise SystemExit(f"Expected the full hero roster; found only {len(heroes)} entries.")
    if not data.get("Patch"):
        raise SystemExit("The bundled catalogue has no patch version.")

    ids = [hero.get("Id", "") for hero in heroes]
    if len(ids) != len(set(ids)) or any(not hero_id for hero_id in ids):
        raise SystemExit("Hero IDs must be present and unique.")
    known_ids = set(ids)
    item_images = data.get("ItemImages", {})
    if not item_images:
        raise SystemExit("The offline catalogue has no item-icon map.")
    for item_name, image in item_images.items():
        if not (IMAGE_DIR / image).is_file():
            raise SystemExit(f"Missing item icon for {item_name}: {image}")

    localized_by_id = {hero["Id"]: hero["Name"] for hero in heroes}
    for hero_id, expected_name in EXPECTED_RUSSIAN_NAMES.items():
        if localized_by_id.get(hero_id) != expected_name:
            raise SystemExit(f"Expected {hero_id} to be named {expected_name!r}, found {localized_by_id.get(hero_id)!r}.")

    service_source = DATA_SERVICE_PATH.read_text(encoding="utf-8")
    localization_source = LOCALIZATION_PATH.read_text(encoding="utf-8")
    builder_source = SEED_BUILDER_PATH.read_text(encoding="utf-8")
    csharp_name_block = localization_source.split("static readonly Dictionary<string, string> HeroNames", 1)[1].split("static readonly Dictionary<string, string> ItemNames", 1)[0]
    builder_name_block = builder_source.split("HERO_NAMES_RU = {", 1)[1].split("\n}", 1)[0]
    csharp_names = dict(re.findall(r'\["([^"]+)"\]\s*=\s*"([^"]+)"', csharp_name_block))
    builder_names = dict(re.findall(r'"([^"]+)"\s*:\s*"([^"]+)"', builder_name_block))
    for hero_id, display_name in localized_by_id.items():
        if csharp_names.get(hero_id) != display_name or builder_names.get(hero_id) != display_name:
            raise SystemExit(f"Russian name for {hero_id} differs between the app, seed data and seed builder.")
    if not set(localized_by_id).issubset(csharp_names) or not set(localized_by_id).issubset(builder_names):
        raise SystemExit("The app and seed builder must contain a Russian name for every bundled hero.")

    completion_method = service_source.split("static IEnumerable<string> GetCompletionItems", 1)[1].split("ImageSource GetItemImage", 1)[0]
    completion_arrays = re.findall(r"new\[\]\s*\{([^}]*)\}", completion_method)
    if not completion_arrays:
        raise SystemExit("No build-completion item sets were found in DataService.")
    completion_items = {name for array in completion_arrays for name in re.findall(r'"([^"]+)"', array)}
    for item_name in completion_items:
        if item_name not in item_images:
            raise SystemExit(f"No offline icon for suggested build-completion item {item_name}.")

    lane_completion = {
        lane.lower(): re.findall(r'"([^"]+)"', values)
        for lane, values in re.findall(r'"(mid|gold|jungle|exp|roam)"\s*=>\s*new\[\]\s*\{([^}]*)\}', completion_method)
    }
    role_fallback_arrays = re.findall(r'new\[\]\s*\{([^}]*)\}', completion_method.split("var roleFallback", 1)[1])
    role_fallbacks = [re.findall(r'"([^"]+)"', values) for values in role_fallback_arrays]
    if len(role_fallbacks) != 3:
        raise SystemExit("Expected mage, marksman and general fallback build item sets.")

    build_count = 0

    for hero in heroes:
        slug = hero["Id"]
        if not hero.get("Name") or not hero.get("NameEn"):
            raise SystemExit(f"Missing Russian or English name for {slug}.")
        if not re.search(r"[А-Яа-яЁё]", hero["Name"]):
            raise SystemExit(f"The Russian display name for {slug} is not localized.")
        unknown_lanes = set(hero.get("Lanes", [])) - VALID_LANES
        if unknown_lanes:
            raise SystemExit(f"Unknown lane code(s) for {slug}: {', '.join(sorted(unknown_lanes))}.")
        image = hero.get("Image", "")
        if not image or not (IMAGE_DIR / image).is_file():
            raise SystemExit(f"Missing bundled portrait for {slug}: {image}")
        for counter in hero.get("Counters", []):
            if counter.get("HeroId") not in known_ids:
                raise SystemExit(f"Unknown counter hero {counter.get('HeroId')} for {slug}.")
        for build in hero.get("Builds", []):
            if not build.get("Items"):
                raise SystemExit(f"Build without items for {slug}.")
            for item_name in build["Items"]:
                if item_name not in item_images:
                    raise SystemExit(f"No offline item icon for {item_name} in {slug}'s build.")
            core = list(dict.fromkeys(build["Items"][:3]))
            lane_items = lane_completion.get(build.get("Lane", "").lower(), [])
            roles = hero.get("Roles", [])
            fallback = role_fallbacks[0] if "Mage" in roles else role_fallbacks[1] if "Marksman" in roles else role_fallbacks[2]
            completed = list(core)
            for item_name in lane_items + fallback:
                if item_name not in completed and item_name in item_images:
                    completed.append(item_name)
                if len(completed) == 6:
                    break
            if len(completed) != 6:
                raise SystemExit(f"{slug}'s {build.get('Lane')} build has only {len(completed)} of 6 icon-backed slots.")
            build_count += 1

    print(f"Validated {len(heroes)} localized heroes, {len(ids)} unique IDs, {len(item_images)} item icons, {len(completion_items)} build-completion items, {build_count} complete six-slot builds and {len(heroes)} portraits (patch {data['Patch']}).")


if __name__ == "__main__":
    main()

# Mewar World — Office PC Integration & Test Notes

## Included data

- `Assets/Data/MewarMapLocations.json`: 51 Mewar POIs with English/Hindi display names, sectors, gameplay tiers and interior-template assignments.
- `Assets/Data/WagadMapLocations.json`: 7 Wagad expansion POIs. This is data-only; it does not create the Wagad scene.
- Canonical-name validation rejects a Bovas alias and rejects Kad/Kड़ being appended to Sarsiya.

## Tactical map

The generated Aravalli scene now receives a `Mewar_Map_System` root with `MewarMapDataLoader` and `MewarTacticalMapUI`. The runtime overlay is opened with the MAP button and contains a numbered sector schematic plus a scrollable bilingual POI list. Selecting either a marker or a list row shows the POI name, sector and loot tier.

**Coordinate integrity:** POI `geoReference` and `mapPosition` values remain null until supplied by the editor-time GIS bake. Until then, marker positions are a clearly labelled sector schematic, not surveyed geographic placement. Do not treat the schematic as a real-world scale map.

## Interior greybox generation

Use **Aaravali → World → Generate Mewari Interior Prefabs**. The editor tool creates:

- `MewariVillageHouse_Small`
- `MewariVillageHouse_KeluposhDouble`
- `HeritageFortAndPalace`
- `ForestOutpostAndTemple`

These are structural greybox prefabs with courtyard/padva/chulha/roof-access and loot marker transforms. Replace primitive geometry and flat materials with commissioned or licensed photorealistic assets before release.

## Office PC test sequence

1. Checkout `feature/unity6-online-foundation` and open with Unity `6000.0.28f1`.
2. Wait for package import and script compilation. Resolve any Console error before continuing.
3. Run **Aaravali → ONE-CLICK: Generate And Save Lite Scenes**. The Aravalli world builder installs the Mewar map system into the generated `03_BattleRoyale_Aravalli` scene.
4. Run **Aaravali → World → Generate Mewari Interior Prefabs**.
5. Open `03_BattleRoyale_Aravalli`, enter Play Mode, tap **MAP**, check all 51 POI names, Hindi/English toggle integration and marker/list selection.
6. Run **Aaravali → BUILD CHECKLIST: Scenes + Shaders + Build Support**.
7. Build Android Development APK and Linux Dedicated Server using the existing build menu entries.

## Build safety

No workflow YAML, package manifest, build method, build target, or existing Android/Linux output path is changed by this map integration. A successful source push is not proof of a successful Unity compile or platform build; record the local Unity Console and BuildReport results separately.

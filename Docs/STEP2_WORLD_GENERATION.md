# Step 2 — 3D World & Mewari Village Generation

## What is included
- `MewarWorldGenerator`: uses the existing 31 georeferenced records in `MewarMapLocations.json`; Equirectangular metres conversion around mean latitude; unresolved records are never assigned invented coordinates.
- A selectable WGS84 centre and fixed 4–6 km play crop. Default centre is Bovas (24.276678, 73.843494); POIs outside the crop are not pulled into the map or falsely placed.
- Procedural Aravalli relief greybox, in-crop POI anchors, low-complexity road strip meshes and water placeholders keyed to Jaisamand, Pichola and Fateh Sagar records.
- Village-house greyboxes auto-generated around in-crop POIs whose template is `MewariVillageHouse_*`.
- `MewariInteriorPrefabBuilder`: procedural exterior/interior house greybox with mud/stone walls, keluposh roof, boundary wall, handpump, bilingual sign, courtyard, padva, rooms, chulha, windows, ladder and loot anchor transforms.
- `MewarNearbyPoiHUD`: nearest mapped POI label after player ground contact.
- Editor menu commands to wire the battle royale scene and build the greybox.

## Important GIS accuracy boundary
This commit does not include licensed SRTM raster tiles, reviewed OSM road/building extracts, or authored photorealistic PBR assets. The heightmap and roads are clearly procedural greybox output; they are not surveyed terrain/road geometry. Lake shapes are simple placeholder surfaces centred on existing POI pins, not traced shorelines. The 31 GPS records span a wider Mewar region than a contiguous 4–6 km crop; only points inside the selected crop are instantiated. Change the generator's WGS84 crop centre in the Inspector to build a different local sector (for example, around Jaisamand). Do not describe this as a fully accurate 3D replica until the QGIS/DEM/OSM bake pipeline in `MEWAR_GIS_AND_WORLD_BAKE.md` is completed.

## Unity Editor setup
1. Pull `feature/unity6-online-foundation` and open with Unity 6000.0.28f1.
2. Open `Assets/Scenes/03_BattleRoyale_Aravalli.unity`.
3. Run **AARAVALI → Mewar → Setup Battle Royale World**. Save if Unity prompts.
4. Run **AARAVALI → Mewar → Build World (Procedural Greybox)**.
5. The generated TerrainData is saved under `Assets/Generated/MewarTerrainData.asset`. Assign URP-compatible shared materials to the generator and house builder for final styling.
6. Ensure the local player GameObject is tagged `Player`; the HUD waits for CharacterController grounding (or a ground raycast) and shows the nearest in-crop mapped POI.
7. Play in Editor. Default crop is centred on Bovas; inspect Bovas / बोवस, Sarsiya / सर्सीया and other points that fall inside the crop. To test the lake sector, change the crop centre to the Jaisamand coordinates and rebuild.
8. Before Android release, replace greybox elevation/roads/water with licensed SRTM 30 m DEM and reviewed OSM vectors, bake meshes/lighting, and profile on physical 2–4 GB devices.

## Mobile constraints
- Terrain resolution defaults to 513; no runtime network or raster download.
- Road strips use a single mesh per segment; water and props disable shadow casting.
- Shared materials enable GPU instancing. Use 1K atlases, LODs, occlusion, baked lighting, short shadow distance and pooled loot in production.
- Loot anchors are only placement markers. The authoritative match/server must spawn and validate loot contents.
- The procedural house builder is a greybox, not photorealistic art. Replace primitive geometry with authored low-poly/PBR atlased assets before visual acceptance.

# Mewar GIS and World Bake (Editor-time only)

## Runtime constraints
- No Google Maps 3D Tiles, remote raster requests, geocoding, or map API calls at runtime.
- Bake all elevation, roads, water, footprints, and POI projections into local Unity assets before building.
- The 4–6 km play area is a gameplay crop, not a claim that every named Mewar location fits in one contiguous real-world square. Build a selected contiguous sector or use a compressed/stitched playable region and disclose that design choice.
- The JSON intentionally leaves `geoReference` and `mapPosition` null until verified source coordinates are imported. Do not invent coordinates or arrange POIs by hand and label them geographic truth.

## Recommended editor pipeline
1. In QGIS, load a licensed/redistributable SRTM 30 m DEM covering the selected Mewar crop. Reproject to a local metric CRS (UTM zone appropriate to the crop), clip to the chosen 4 km or 6 km square, and export a 16-bit single-channel height raster.
2. Normalize elevation to the chosen Unity vertical range and export a raw 16-bit heightmap matching the Unity Terrain heightmap resolution (e.g. 1025 for a 6 km terrain; use 513 for a lower-memory 4 km terrain). Record min/max elevation and CRS in the bake manifest.
3. Load OpenStreetMap roads, waterways, and building footprints in QGIS. Review OSM attribution/licence obligations. Google Open Buildings data may be used only where its dataset licence and attribution terms permit; do not scrape Google Maps building geometry.
4. Clip/vector-simplify the roads, waterways and building polygons to the same crop. Export roads/footprints as GeoJSON or a documented local CSV with projected metric coordinates. Keep this as editor source data; convert to meshes/prefabs during the bake, not at runtime.
5. Import heightmap as a Unity TerrainData asset. Bake road splines/meshes, water surfaces, building placement transforms, village clusters, stone walls, thor fencing, handpumps and bilingual road milestones into scene/prefab assets.
6. Verify every named POI against a trustworthy gazetteer or field-verified coordinate. Project WGS84 lat/long into the same local CRS, then normalize X/Z into [0,1] for the tactical map. Set JSON `geoReference` and `mapPosition` only after this check.
7. Use procedural interiors only for unseen interior spaces. They are fictional gameplay layouts, not satellite-derived facts. Keep loot count and roof access per template; randomize loot contents server-side.

## Visual and mobile performance gates
- Photorealism requires commissioned/licensed PBR meshes, 2K/1K texture atlases, LODs, baked lighting, occlusion, GPU instancing, impostors and conservative shadow distance. The generated prefab builder is a structural greybox only.
- For 2–4 GB RAM devices, target ASTC where supported with ETC2 fallback, 1K textures for common props, additive sector loading, pooled wildlife/loot, limited real-time lights, and a 256px minimap render texture at <=10 Hz.
- Profile on physical low-memory Android devices. 60 FPS is a target, not guaranteed by this data pipeline; measure GPU/CPU frame time, thermal throttling, memory peaks and network bandwidth.
- Do not claim a 60-player match or photorealistic visual quality until device and dedicated-server tests pass.

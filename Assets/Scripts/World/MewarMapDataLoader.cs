using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aaravali.Lite.World
{
    [Serializable] public sealed class MewarMapLocationData
    {
        public string id, nameEn, nameHi, sector, tier, biome, interiorTemplate, notes, coordinateStatus, coordinateSource, coordinateSourceUrl;
        public MewarGeoReference geoReference;
        public MewarMapPosition mapPosition;
    }
    [Serializable] public sealed class MewarGeoReference { public double latitude, longitude; }
    [Serializable] public sealed class MewarMapPosition { public float x, y; }
    [Serializable] public sealed class MewarInteriorTemplateData
    {
        public string[] rooms; public int lootSpots, windows; public bool roofAccess;
    }
    [Serializable] public sealed class MewarMapDocument
    {
        public string mapId, mapNameEn, mapNameHi, regionCoverage;
        public int targetWorldSizeKm, minimumWorldSizeKm, maximumWorldSizeKm;
        public MewarMapLocationData[] locations;
        public MewarInteriorTemplateCollection interiorTemplates;
    }
    [Serializable] public sealed class MewarInteriorTemplateCollection
    {
        public MewarInteriorTemplateData MewariVillageHouse_Small;
        public MewarInteriorTemplateData MewariVillageHouse_KeluposhDouble;
        public MewarInteriorTemplateData HeritageFortAndPalace;
        public MewarInteriorTemplateData ForestOutpostAndTemple;
    }

    [DisallowMultipleComponent]
    public sealed class MewarMapDataLoader : MonoBehaviour
    {
        [SerializeField] private TextAsset mapJson;
        [SerializeField] private bool loadOnAwake = true;
        public MewarMapDocument Data { get; private set; }
        public IReadOnlyList<MewarMapLocationData> Locations => Data?.locations ?? Array.Empty<MewarMapLocationData>();
        public event Action<MewarMapDocument> Loaded;

        private void Awake() { if (loadOnAwake) Load(); }
        public bool Load()
        {
            if (mapJson == null) { Debug.LogError("[MewarMap] Assign MewarMapLocations.json TextAsset.", this); return false; }
            try
            {
                var parsed = JsonUtility.FromJson<MewarMapDocument>(mapJson.text);
                if (parsed == null || string.IsNullOrWhiteSpace(parsed.mapId) || parsed.locations == null)
                    throw new FormatException("Map JSON is missing mapId or locations.");
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var location in parsed.locations)
                {
                    if (location == null || string.IsNullOrWhiteSpace(location.id) || !ids.Add(location.id))
                        throw new FormatException("Map contains a null location, blank id, or duplicate id.");
                    if (string.IsNullOrWhiteSpace(location.nameEn) || string.IsNullOrWhiteSpace(location.nameHi) ||
                        string.IsNullOrWhiteSpace(location.sector))
                        throw new FormatException("Map location " + location.id + " is missing a bilingual name or sector.");
                    if (location.id == "bovas_village" &&
                        (location.nameEn != "Bovas" || location.nameHi != "बोवस"))
                        throw new FormatException("Canonical Bovas spelling must be Bovas / बोवस.");
                    if (location.id == "sarsiya_village" &&
                        (location.nameEn != "Sarsiya" || location.nameHi != "सर्सीया" ||
                         location.nameEn.IndexOf("Kad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         location.nameHi.IndexOf("कड़", StringComparison.Ordinal) >= 0))
                        throw new FormatException("Canonical Sarsiya spelling must be Sarsiya / सर्सीया, without Kad / कड़.");
                    if (location.nameEn.IndexOf("Bobas", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        location.nameHi.IndexOf("बोब्स", StringComparison.Ordinal) >= 0)
                        throw new FormatException("Invalid Bovas alias found in map data.");
                }
                Data = parsed; Loaded?.Invoke(Data); return true;
            }
            catch (Exception ex) { Debug.LogError("[MewarMap] JSON load failed: " + ex.Message, this); return false; }
        }
        public MewarMapLocationData FindById(string id)
        {
            if (Data?.locations == null) return null;
            foreach (var item in Data.locations) if (item.id == id) return item;
            return null;
        }
    }
}

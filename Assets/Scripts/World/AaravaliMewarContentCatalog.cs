using System;
using UnityEngine;

namespace Aaravali.Lite.World
{
    public enum AaravaliWildlifeSpecies
    {
        Leopard, Deer, Nilgai, WildBoar, SlothBear, Crocodile, Bird
    }

    public enum AaravaliMewarRegion
    {
        Bovas, Jaisamand, KewdeKiNal, LakePichola, FatehSagar, UdaiSagar,
        BadiLake, JagdishTemple, EklingjiTemple, NeemachMataTemple, CityPalace,
        Sajjangarh, Kumbhalgarh, Chittorgarh
    }

    [Serializable]
    public sealed class MewarLocationEntry
    {
        public AaravaliMewarRegion region;
        public string displayNameHindi;
        public string displayNameEnglish;
        [TextArea] public string environmentBrief;
        public Vector2 normalizedMapPosition;
    }

    [Serializable]
    public sealed class MewarWildlifeEntry
    {
        public AaravaliWildlifeSpecies species;
        public string displayNameHindi;
        public string displayNameEnglish;
        [Min(0f)] public float habitatRadius = 70f;
        [Min(0f)] public float fleeRadius = 20f;
        [Min(0f)] public float conservationBonus = 100f;
    }

    [CreateAssetMenu(menuName = "AARAVALI/Mewar Content Catalog", fileName = "MewarContentCatalog")]
    public sealed class AaravaliMewarContentCatalog : ScriptableObject
    {
        [Header("Mewar world locations — map data, not final 3D art")]
        public MewarLocationEntry[] locations;

        [Header("Wildlife species — requires rigged models/animations for visual release")]
        public MewarWildlifeEntry[] wildlife;

        [Header("Cultural outfit asset slots — assign licensed/commissioned character meshes")]
        public GameObject meenaTraditionalOutfitPrefab;
        public GameObject bhilTraditionalOutfitPrefab;
        public GameObject mewarAngarkhaOutfitPrefab;
        public GameObject modernTacticalOutfitPrefab;

        public bool HasCompleteLocationCatalog => locations != null &&
            Enum.GetValues(typeof(AaravaliMewarRegion)).Length == locations.Length;
    }
}

#if UNITY_EDITOR
using System.IO;
using Aaravali.Lite.World;
using UnityEditor;
using UnityEngine;

namespace Aaravali.Lite.Editor
{
    public static class AaravaliMewarCatalogBuilder
    {
        private const string CatalogPath = "Assets/Resources/MewarContentCatalog.asset";

        public static void EnsureCatalog()
        {
            if (AssetDatabase.LoadAssetAtPath<AaravaliMewarContentCatalog>(CatalogPath) != null) return;
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

            var catalog = ScriptableObject.CreateInstance<AaravaliMewarContentCatalog>();
            catalog.locations = new[]
            {
                Location(AaravaliMewarRegion.Bovas, "बोवस", "Bovas", "Rural Mewar village, fields, farmsteads, paths and chaupal.", .12f,.72f),
                Location(AaravaliMewarRegion.Jaisamand, "जयसमंद झील", "Jaisamand Lake", "Large lake, island landforms, stone ghats and shoreline.", .24f,.62f),
                Location(AaravaliMewarRegion.KewdeKiNal, "केवड़े की नाल", "Kewde Ki Nal", "Aravalli mountain pass with dense dry-deciduous forest.", .34f,.42f),
                Location(AaravaliMewarRegion.LakePichola, "पिछोला झील", "Lake Pichola", "Historic urban lake, ghats and island palaces.", .52f,.66f),
                Location(AaravaliMewarRegion.FatehSagar, "फ़तेहसागर झील", "Fateh Sagar Lake", "Udaipur lake basin and surrounding hills.", .54f,.72f),
                Location(AaravaliMewarRegion.UdaiSagar, "उदयसागर झील", "Udai Sagar Lake", "Reservoir shoreline and rural approach roads.", .65f,.55f),
                Location(AaravaliMewarRegion.BadiLake, "बड़ी झील", "Badi Lake", "Hilly lake basin and rocky overlooks.", .43f,.79f),
                Location(AaravaliMewarRegion.JagdishTemple, "जगदीश मंदिर", "Jagdish Temple", "Historic temple precinct and old-city lanes.", .52f,.65f),
                Location(AaravaliMewarRegion.EklingjiTemple, "एकलिंगजी मंदिर", "Eklingji Temple", "Temple complex and surrounding settlement.", .58f,.86f),
                Location(AaravaliMewarRegion.NeemachMataTemple, "नीमच माता मंदिर", "Neemach Mata Temple", "Hilltop shrine and steep hillside paths.", .56f,.77f),
                Location(AaravaliMewarRegion.CityPalace, "सिटी पैलेस", "City Palace", "Historic palace complex overlooking Lake Pichola.", .51f,.65f),
                Location(AaravaliMewarRegion.Sajjangarh, "सज्जनगढ़", "Sajjangarh / Monsoon Palace", "Hilltop palace, ridgelines and panoramic viewpoints.", .42f,.71f),
                Location(AaravaliMewarRegion.Kumbhalgarh, "कुंभलगढ़ किला", "Kumbhalgarh Fort", "Mountain fort with extensive ramparts and bastions.", .30f,.91f),
                Location(AaravaliMewarRegion.Chittorgarh, "चित्तौड़गढ़ किला", "Chittorgarh Fort", "Large hill fort, walls and Vijay Stambh landmark.", .83f,.36f)
            };
            catalog.wildlife = new[]
            {
                Wildlife(AaravaliWildlifeSpecies.Leopard,"तेंदुआ","Leopard",95f,28f,250f),
                Wildlife(AaravaliWildlifeSpecies.Deer,"हिरण","Deer",85f,22f,100f),
                Wildlife(AaravaliWildlifeSpecies.Nilgai,"नीलगाय","Nilgai",110f,24f,120f),
                Wildlife(AaravaliWildlifeSpecies.WildBoar,"जंगली सूअर","Wild Boar",65f,18f,130f),
                Wildlife(AaravaliWildlifeSpecies.SlothBear,"भालू","Sloth Bear",75f,25f,200f),
                Wildlife(AaravaliWildlifeSpecies.Crocodile,"मगरमच्छ","Crocodile",45f,12f,180f),
                Wildlife(AaravaliWildlifeSpecies.Bird,"पक्षी","Bird",120f,16f,60f)
            };
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("AARAVALI: Mewar content catalog created with 14 location records and 7 wildlife species. Assign commissioned/ licensed character, animal and environment art prefabs in the catalog before visual release.");
        }

        private static MewarLocationEntry Location(AaravaliMewarRegion region, string hi, string en, string brief, float x, float y) =>
            new MewarLocationEntry { region = region, displayNameHindi = hi, displayNameEnglish = en, environmentBrief = brief, normalizedMapPosition = new Vector2(x,y) };

        private static MewarWildlifeEntry Wildlife(AaravaliWildlifeSpecies species, string hi, string en, float habitat, float flee, float bonus) =>
            new MewarWildlifeEntry { species = species, displayNameHindi = hi, displayNameEnglish = en, habitatRadius = habitat, fleeRadius = flee, conservationBonus = bonus };
    }
}
#endif

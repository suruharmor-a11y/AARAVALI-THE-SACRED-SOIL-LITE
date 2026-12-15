#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aaravali.Lite.Editor
{
    /// <summary>Repairs common URP magenta materials and applies mobile orientation/font settings.</summary>
    public static class AaravaliMobileRenderingFixes
    {
        [MenuItem("Aaravali/FIX: URP Magenta + Landscape + Hindi Font")]
        public static void ApplyAll()
        {
            ApplyLandscape();
            AssignUrpPipeline();
            ConvertMaterials();
            ConfigureDevanagariFallback();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AARAVALI mobile fixes applied. Review warnings for missing URP pipeline or Noto Sans Devanagari TMP font asset.");
        }

        public static void ApplyLandscape()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
        }

        private static void AssignUrpPipeline()
        {
            string[] ids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            RenderPipelineAsset urp = ids.Select(id => AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(id)))
                .FirstOrDefault(asset => asset != null && asset.GetType().Name == "UniversalRenderPipelineAsset");
            if (urp == null)
            {
                Debug.LogWarning("AARAVALI: No UniversalRenderPipelineAsset found in Assets. Install/restore URP and create/assign a URP Pipeline Asset before building; materials alone cannot fix a missing pipeline.");
                return;
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            EditorUtility.SetDirty(urp);
        }

        private static void ConvertMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("AARAVALI: URP/Lit shader is unavailable. Check URP package import and render pipeline.");
                return;
            }

            int converted = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) continue;
                bool missingOrUnsupported = material.shader == null || !material.shader.isSupported;
                bool wrongPipeline = material.shader != lit &&
                    (material.shader.name == "Standard" || material.shader.name.IndexOf("Legacy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     material.shader.name.IndexOf("Hidden/InternalErrorShader", StringComparison.OrdinalIgnoreCase) >= 0);
                if (!missingOrUnsupported && !wrongPipeline) continue;

                Color baseColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") :
                    material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
                Texture baseMap = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") :
                    material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                material.shader = lit;
                material.SetColor("_BaseColor", baseColor);
                if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
                EditorUtility.SetDirty(material);
                converted++;
            }
            Debug.Log($"AARAVALI: converted {converted} missing/legacy materials to URP/Lit. Existing valid URP shaders were preserved.");
        }

        private static void ConfigureDevanagariFallback()
        {
            TMP_FontAsset devanagari = AssetDatabase.FindAssets("Noto Sans Devanagari t:TMP_FontAsset", new[] { "Assets" })
                .Select(id => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(id)))
                .FirstOrDefault(font => font != null);
            TMP_FontAsset defaultFont = null;
            try
            {
                // TMP_Settings.defaultFontAsset dereferences the Resources/TMP Settings
                // asset internally. On a fresh project it may not exist yet, even while
                // the TMP importer window is open or has just been closed.
                defaultFont = TMP_Settings.defaultFontAsset;
            }
            catch (NullReferenceException)
            {
                Debug.LogWarning("AARAVALI: TMP Settings asset is not available yet. Import TMP Essential Resources from Window > TextMeshPro > Import TMP Essential Resources, then rerun this setup. Hindi fallback configuration was safely skipped.");
                return;
            }

            if (defaultFont == null)
            {
                Debug.LogWarning("AARAVALI: TMP default font is not configured. Import TMP Essential Resources, then assign a default TMP Font Asset in TMP Settings.");
                return;
            }
            if (devanagari == null)
            {
                Debug.LogWarning("AARAVALI: Noto Sans Devanagari TMP Font Asset was not found under Assets. The fallback hook is ready, but the font asset must be imported; a system TTF alone is not enough.");
                return;
            }
            if (defaultFont.fallbackFontAssetTable == null)
            {
                Debug.LogWarning("AARAVALI: TMP default font fallback list is unavailable in this TMP version.");
                return;
            }
            if (!defaultFont.fallbackFontAssetTable.Contains(devanagari))
                defaultFont.fallbackFontAssetTable.Add(devanagari);
            EditorUtility.SetDirty(defaultFont);
            EditorUtility.SetDirty(devanagari);
            Debug.Log("AARAVALI: Noto Sans Devanagari added to TMP default font fallback.");
        }
    }
}
#endif

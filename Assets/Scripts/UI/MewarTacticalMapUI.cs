using System.Collections.Generic;
using Aaravali.Lite.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Low-cost tactical POI list/marker overlay. Positions are shown only when GIS-baked normalized coordinates exist.</summary>
    public sealed class MewarTacticalMapUI : MonoBehaviour
    {
        [SerializeField] private MewarMapDataLoader mapLoader;
        [SerializeField] private RectTransform markerRoot;
        [SerializeField] private RectTransform poiListRoot;
        [SerializeField] private RectTransform markerPrefab;
        [SerializeField] private TMP_Text mapTitle;
        [SerializeField] private TMP_Text selectedPoiLabel;
        [SerializeField] private bool showHindi = true;
        private readonly List<GameObject> generated = new();

        private void OnEnable()
        {
            if (mapLoader != null) mapLoader.Loaded += Rebuild;
            if (mapLoader != null && mapLoader.Data != null) Rebuild(mapLoader.Data);
        }
        private void OnDisable() { if (mapLoader != null) mapLoader.Loaded -= Rebuild; }
        public void SetHindi(bool value) { showHindi = value; if (mapLoader != null && mapLoader.Data != null) Rebuild(mapLoader.Data); }

        private void Rebuild(MewarMapDocument data)
        {
            ClearGenerated();
            if (mapTitle != null) mapTitle.text = showHindi ? data.mapNameHi : data.mapNameEn;
            if (data.locations == null) return;
            foreach (var poi in data.locations)
            {
                string label = showHindi ? poi.nameHi : poi.nameEn;
                if (poiListRoot != null)
                {
                    var row = new GameObject("POI_" + poi.id, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    row.transform.SetParent(poiListRoot, false); generated.Add(row);
                    var text = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                    text.transform.SetParent(row.transform, false);
                    var t = text.GetComponent<TextMeshProUGUI>(); t.text = label + "  •  " + poi.tier;
                    t.font = TMP_Settings.defaultFontAsset; t.fontSize = 18; t.color = Color.white;
                    t.alignment = TextAlignmentOptions.MidlineLeft; t.enableWordWrapping = false;
                }
                if (markerRoot != null && markerPrefab != null && poi.mapPosition != null)
                {
                    var marker = Instantiate(markerPrefab, markerRoot); marker.anchoredPosition =
                        new Vector2((poi.mapPosition.x - .5f) * markerRoot.rect.width, (poi.mapPosition.y - .5f) * markerRoot.rect.height);
                    marker.gameObject.name = "POI_Marker_" + poi.id; generated.Add(marker.gameObject);
                    var labelText = marker.GetComponentInChildren<TMP_Text>(); if (labelText != null) labelText.text = label;
                }
            }
            if (selectedPoiLabel != null) selectedPoiLabel.text = data.locations.Length + " POIs";
        }
        private void ClearGenerated() { foreach (var item in generated) if (item != null) Destroy(item); generated.Clear(); }
    }
}

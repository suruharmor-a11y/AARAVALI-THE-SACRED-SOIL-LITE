using System;
using System.Collections.Generic;
using Aaravali.Lite.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>
    /// Runtime tactical map overlay. POI positions without GIS coordinates are shown on a clearly
    /// labelled sector schematic; no synthetic values are written back as geographic coordinates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MewarTacticalMapUI : MonoBehaviour
    {
        [SerializeField] private MewarMapDataLoader mapLoader;
        [SerializeField] private bool showHindi = true;

        private Canvas canvas;
        private GameObject panel;
        private RectTransform markerRoot;
        private RectTransform listRoot;
        private TMP_Text titleText;
        private TMP_Text selectedText;
        private TMP_Text modeText;
        private readonly List<GameObject> generated = new List<GameObject>();
        private bool built;

        private void Awake()
        {
            if (mapLoader == null) mapLoader = GetComponent<MewarMapDataLoader>();
            EnsureCanvas();
            if (mapLoader != null)
            {
                mapLoader.Loaded += Rebuild;
                if (mapLoader.Data == null) mapLoader.Load();
                else Rebuild(mapLoader.Data);
            }
            else Debug.LogError("[MewarMapUI] MewarMapDataLoader is missing.", this);
        }

        private void OnDestroy()
        {
            if (mapLoader != null) mapLoader.Loaded -= Rebuild;
        }

        public void SetHindi(bool value)
        {
            showHindi = value;
            if (mapLoader != null && mapLoader.Data != null) Rebuild(mapLoader.Data);
        }

        public void ToggleMap()
        {
            if (panel == null) return;
            if (!built && mapLoader != null && mapLoader.Data != null) Rebuild(mapLoader.Data);
            panel.SetActive(!panel.activeSelf);
        }

        private void EnsureCanvas()
        {
            var canvasObject = new GameObject("Mewar_Tactical_Map_Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            Button open = CreateButton(canvasObject.transform, "Open_Map_Button", "MAP", new Vector2(1, 1),
                new Vector2(-82, -58), new Vector2(132, 64), new Color(.12f, .16f, .13f, .94f));
            open.onClick.AddListener(ToggleMap);

            panel = new GameObject("Tactical_Map_Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .5f);
            panelRect.pivot = new Vector2(.5f, .5f);
            panelRect.sizeDelta = new Vector2(1660, 900);
            panel.GetComponent<Image>().color = new Color(.035f, .055f, .045f, .97f);
            panel.SetActive(false);

            titleText = CreateText(panel.transform, "Map_Title", "MEWAR: THE SACRED SOIL", 34,
                new Vector2(0, 1), new Vector2(0, -48), new Vector2(1050, 58), TextAlignmentOptions.Center);
            modeText = CreateText(panel.transform, "Map_Mode", "SECTOR SCHEMATIC • GIS COORDINATES PENDING",
                16, new Vector2(0, 1), new Vector2(0, -92), new Vector2(1050, 32), TextAlignmentOptions.Center);
            selectedText = CreateText(panel.transform, "Selected_POI", "Select a POI", 20,
                new Vector2(0, 0), new Vector2(0, 34), new Vector2(1050, 44), TextAlignmentOptions.Center);

            var board = new GameObject("Sector_Schematic_Board", typeof(RectTransform), typeof(Image));
            board.transform.SetParent(panel.transform, false);
            var boardRect = board.GetComponent<RectTransform>();
            boardRect.anchorMin = new Vector2(0, 0);
            boardRect.anchorMax = new Vector2(.57f, 1);
            boardRect.offsetMin = new Vector2(24, 92);
            boardRect.offsetMax = new Vector2(-12, -130);
            board.GetComponent<Image>().color = new Color(.12f, .16f, .13f, 1);
            markerRoot = boardRect;

            var listFrame = new GameObject("POI_List_Frame", typeof(RectTransform), typeof(Image));
            listFrame.transform.SetParent(panel.transform, false);
            var frameRect = listFrame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(.59f, 0);
            frameRect.anchorMax = new Vector2(1, 1);
            frameRect.offsetMin = new Vector2(0, 92);
            frameRect.offsetMax = new Vector2(-24, -130);
            listFrame.GetComponent<Image>().color = new Color(.08f, .10f, .085f, 1);

            var scrollObject = new GameObject("POI_Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollObject.transform.SetParent(listFrame.transform, false);
            var scrollRectTransform = scrollObject.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = Vector2.zero;
            scrollRectTransform.anchorMax = Vector2.one;
            scrollRectTransform.offsetMin = new Vector2(10, 10);
            scrollRectTransform.offsetMax = new Vector2(-24, -10);
            scrollObject.GetComponent<Image>().color = new Color(.08f, .10f, .085f, 1);

            var content = new GameObject("POI_Content", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(scrollObject.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(.5f, 1);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 5;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = scrollRectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            listRoot = contentRect;

            Button close = CreateButton(panel.transform, "Close_Map_Button", "CLOSE", new Vector2(1, 1),
                new Vector2(-100, -48), new Vector2(132, 58), new Color(.35f, .12f, .10f, 1));
            close.onClick.AddListener(() => panel.SetActive(false));
        }

        private void Rebuild(MewarMapDocument data)
        {
            if (data == null || data.locations == null) return;
            if (titleText == null) EnsureCanvas();
            ClearGenerated();
            titleText.text = showHindi ? data.mapNameHi : data.mapNameEn;
            int mappedCount = CalculateGpsMapPositions(data.locations);
            modeText.text = "GPS MAP • " + mappedCount + " GEOREFERENCED / " +
                (data.locations.Length - mappedCount) + " UNRESOLVED";
            for (int i = 0; i < data.locations.Length; i++)
            {
                MewarMapLocationData poi = data.locations[i];
                if (poi == null) continue;
                if (poi.mapPosition != null)
                    CreateMapMarker(poi, i + 1, new Vector2(poi.mapPosition.x, poi.mapPosition.y));
                CreatePoiRow(poi, i + 1);
            }
            selectedText.text = mappedCount + " / " + data.locations.Length + " GPS POIs • " +
                (showHindi ? "स्थान चुनें" : "Select a location");
            built = true;
        }

        // Equirectangular projection: longitude is scaled by cos(mean latitude).
        // Coordinates are normalized into the 0..1 board range with equal scale on both axes.
        private int CalculateGpsMapPositions(MewarMapLocationData[] locations)
        {
            double latSum = 0;
            int count = 0;
            foreach (var poi in locations)
            {
                if (poi?.geoReference == null) continue;
                if (poi.geoReference.latitude < -90 || poi.geoReference.latitude > 90 ||
                    poi.geoReference.longitude < -180 || poi.geoReference.longitude > 180) continue;
                latSum += poi.geoReference.latitude;
                count++;
            }
            if (count == 0) return 0;

            double meanLatRadians = (latSum / count) * Math.PI / 180.0;
            double longitudeScale = Math.Cos(meanLatRadians);
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (var poi in locations)
            {
                poi.mapPosition = null;
                if (poi.geoReference == null) continue;
                double x = poi.geoReference.longitude * longitudeScale;
                double y = poi.geoReference.latitude;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }

            double spanX = Math.Max(0.000001, maxX - minX);
            double spanY = Math.Max(0.000001, maxY - minY);
            double scale = Math.Min(0.92 / spanX, 0.92 / spanY);
            double usedX = spanX * scale, usedY = spanY * scale;
            double offsetX = (1.0 - usedX) * 0.5;
            double offsetY = (1.0 - usedY) * 0.5;

            int mapped = 0;
            foreach (var poi in locations)
            {
                if (poi?.geoReference == null) continue;
                double x = poi.geoReference.longitude * longitudeScale;
                double y = poi.geoReference.latitude;
                poi.mapPosition = new MewarMapPosition
                {
                    x = (float)(offsetX + (x - minX) * scale),
                    y = (float)(offsetY + (y - minY) * scale)
                };
                mapped++;
            }
            return mapped;
        }

        private static Vector2 SectorAnchor(string sector)
        {
            switch (sector)
            {
                case "South-Center": return new Vector2(.50f, .27f);
                case "South-Center Pass": return new Vector2(.42f, .32f);
                case "South-Center Lake": return new Vector2(.63f, .27f);
                case "South-East": return new Vector2(.73f, .30f);
                case "South-West": return new Vector2(.25f, .27f);
                case "South-West Highway": return new Vector2(.18f, .38f);
                case "South": return new Vector2(.50f, .12f);
                case "Center": return new Vector2(.50f, .55f);
                case "Center-West": return new Vector2(.32f, .55f);
                case "West-Center": return new Vector2(.23f, .66f);
                case "East-Center": return new Vector2(.72f, .54f);
                case "North-Center": return new Vector2(.50f, .78f);
                case "North-West": return new Vector2(.25f, .82f);
                case "North": return new Vector2(.52f, .92f);
                case "North-East": return new Vector2(.78f, .78f);
                case "East": return new Vector2(.91f, .55f);
                default: return new Vector2(.5f, .5f);
            }
        }

        private void CreateMapMarker(MewarMapLocationData poi, int number, Vector2 normalized)
        {
            var button = CreateButton(markerRoot, "POI_Marker_" + poi.id, number.ToString("00"),
                normalized, Vector2.zero, new Vector2(42, 42), new Color(.72f, .49f, .20f, .98f));
            button.onClick.AddListener(() => SelectPoi(poi));
            generated.Add(button.gameObject);
        }

        private void CreatePoiRow(MewarMapLocationData poi, int number)
        {
            string name = showHindi ? poi.nameHi : poi.nameEn;
            string status = poi.geoReference == null ? (showHindi ? "असत्यापित" : "UNRESOLVED") :
                (poi.coordinateStatus == "approximate" ? "APPROX" : "GPS");
            string label = number.ToString("00") + "  " + name + "  •  " + poi.sector + "  •  " + status;
            Button row = CreateButton(listRoot, "POI_Row_" + poi.id, label, new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(600, 46), new Color(.17f, .21f, .17f, 1));
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 46;
            layout.preferredHeight = 46;
            row.onClick.AddListener(() => SelectPoi(poi));
            generated.Add(row.gameObject);
        }

        private void SelectPoi(MewarMapLocationData poi)
        {
            if (selectedText == null || poi == null) return;
            string name = showHindi ? poi.nameHi : poi.nameEn;
            string geo = poi.geoReference != null
                ? (poi.coordinateStatus == "approximate" ? "≈ " : "") + poi.geoReference.latitude.ToString("F6") + ", " + poi.geoReference.longitude.ToString("F6")
                : (showHindi ? "GPS सत्यापन बाकी" : "GPS unresolved");
            selectedText.text = name + "  •  " + poi.sector + "  •  " + poi.tier + "  •  " + geo;
        }

        private Button CreateButton(Transform parent, string objectName, string label, Vector2 anchor,
            Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            var text = CreateText(go.transform, "Label", label, 14, new Vector2(.5f, .5f),
                Vector2.zero, size - new Vector2(8, 4), TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 9;
            text.fontSizeMax = 18;
            return go.GetComponent<Button>();
        }

        private TMP_Text CreateText(Transform parent, string objectName, string value, float fontSize,
            Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            text.enableWordWrapping = false;
            return text;
        }

        private void ClearGenerated()
        {
            foreach (GameObject item in generated)
                if (item != null) Destroy(item);
            generated.Clear();
        }
    }
}

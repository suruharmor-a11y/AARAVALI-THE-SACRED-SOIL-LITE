using Aaravali.Lite.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Runtime-built optic/gyro tuning panel. One optic selector exposes independent look, ADS and gyro curves.</summary>
    public sealed class AimSensitivityPanel : MonoBehaviour
    {
        private static readonly string[] ScopeNames =
        {
            "TPP Camera", "FPP Camera", "Iron / Red Dot / Holo",
            "2x Optic", "3x Optic", "4x Optic", "6x Optic", "8x Optic"
        };

        private Canvas canvas;
        private GameObject panel;
        private Button scopeDropdown;
        private Button gyroModeDropdown;
        private int gyroModeIndex;
        private Slider lookSlider;
        private Slider adsSlider;
        private Slider gyroSlider;
        private Slider freeLookSlider;
        private TMP_Text freeLookValue;
        private TMP_Text lookValue;
        private TMP_Text adsValue;
        private TMP_Text gyroValue;
        private Button scopeGyroButton;
        private Button invertXButton;
        private Button invertYButton;
        private int selectedScope;
        private bool scopeGyro = true;
        private bool invertX;
        private bool invertY;

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            AimSensitivitySettings.Load();
            TMP_Settings.LoadDefaultSettings();
            BuildPanel();
        }

        private void BuildPanel()
        {
            Button open = MakeButton(transform, "SENSITIVITY", new Vector2(145f, -75f),
                new Vector2(230f, 72f), new Vector2(0f, 1f));
            open.onClick.AddListener(() => panel.SetActive(!panel.activeSelf));

            panel = new GameObject("Aim_Gyro_Settings_Panel",
                typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            RectTransform root = panel.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(850f, 1260f);
            root.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.035f, 0.075f, 0.13f, 0.97f);

            MakeText(panel.transform, "AIM & GYROSCOPE", new Vector2(0f, -35f), new Vector2(760f, 65f), 34f);
            Button close = MakeButton(panel.transform, "CLOSE", new Vector2(345f, -40f),
                new Vector2(120f, 60f), new Vector2(0.5f, 1f));
            close.onClick.AddListener(() => panel.SetActive(false));

            scopeDropdown = MakeButton(panel.transform, "OPTIC: TPP Camera", new Vector2(0f, -145f), new Vector2(650f, 68f), new Vector2(0.5f, 1f));
            scopeDropdown.onClick.AddListener(() => { selectedScope = (selectedScope + 1) % ScopeNames.Length; scopeDropdown.GetComponentInChildren<TMP_Text>().text = "OPTIC: " + ScopeNames[selectedScope]; RefreshScopeValues(); });

            lookSlider = MakeSlider(panel.transform, "CAMERA / LOOK", -260f, out lookValue);
            adsSlider = MakeSlider(panel.transform, "ADS / FIRING", -410f, out adsValue);
            gyroSlider = MakeSlider(panel.transform, "GYROSCOPE", -560f, out gyroValue);
            freeLookSlider = MakeSlider(panel.transform, "FREE-LOOK CAMERA", -660f, out freeLookValue);

            gyroModeDropdown = MakeButton(panel.transform, "GYRO: OFF", new Vector2(0f, -790f), new Vector2(650f, 68f), new Vector2(0.5f, 1f));
            gyroModeDropdown.onClick.AddListener(() => { gyroModeIndex = (gyroModeIndex + 1) % 3; AimSensitivitySettings.SetGyroMode((GyroscopeMode)gyroModeIndex); gyroModeDropdown.GetComponentInChildren<TMP_Text>().text = "GYRO: " + new[] { "OFF", "ALWAYS ON", "SCOPE ONLY" }[gyroModeIndex]; });

            scopeGyroButton = MakeButton(panel.transform, "SCOPE GYRO", new Vector2(-230f, -890f),
                new Vector2(230f, 70f), new Vector2(0.5f, 1f));
            scopeGyroButton.onClick.AddListener(() =>
            {
                scopeGyro = !scopeGyro;
                AimSensitivitySettings.SetScopeGyro(scopeGyro);
                RefreshToggleLabels();
            });

            invertXButton = MakeButton(panel.transform, "INVERT X", new Vector2(0f, -890f),
                new Vector2(190f, 70f), new Vector2(0.5f, 1f));
            invertXButton.onClick.AddListener(() =>
            {
                invertX = !invertX;
                AimSensitivitySettings.SetGyroInvert(invertX, invertY);
                RefreshToggleLabels();
            });

            invertYButton = MakeButton(panel.transform, "INVERT Y", new Vector2(230f, -890f),
                new Vector2(190f, 70f), new Vector2(0.5f, 1f));
            invertYButton.onClick.AddListener(() =>
            {
                invertY = !invertY;
                AimSensitivitySettings.SetGyroInvert(invertX, invertY);
                RefreshToggleLabels();
            });

            Button save = MakeButton(panel.transform, "SAVE & APPLY", new Vector2(-150f, -1060f),
                new Vector2(260f, 76f), new Vector2(0.5f, 1f));
            save.onClick.AddListener(AimSensitivitySettings.Save);
            Button reset = MakeButton(panel.transform, "RESET DEFAULT", new Vector2(150f, -1060f),
                new Vector2(260f, 76f), new Vector2(0.5f, 1f));
            reset.onClick.AddListener(() =>
            {
                AimSensitivitySettings.ResetToDefaults();
                scopeGyro = true; invertX = false; invertY = false;
                gyroModeIndex = 0;
                gyroModeDropdown.GetComponentInChildren<TMP_Text>().text = "GYRO: OFF";
                RefreshScopeValues();
                RefreshToggleLabels();
            });

            scopeGyro = AimSensitivitySettings.ScopeGyroEnabled;
            invertX = AimSensitivitySettings.InvertGyroX;
            invertY = AimSensitivitySettings.InvertGyroY;
            gyroModeIndex = (int)AimSensitivitySettings.GyroMode;
            gyroModeDropdown.GetComponentInChildren<TMP_Text>().text = "GYRO: " + new[] { "OFF", "ALWAYS ON", "SCOPE ONLY" }[gyroModeIndex];
            scopeDropdown.GetComponentInChildren<TMP_Text>().text = "OPTIC: " + ScopeNames[selectedScope];
            lookSlider.onValueChanged.AddListener(value => SetValue(0, value));
            adsSlider.onValueChanged.AddListener(value => SetValue(1, value));
            gyroSlider.onValueChanged.AddListener(value => SetValue(2, value));
            freeLookSlider.onValueChanged.AddListener(value => SetValue(3, value));
            RefreshScopeValues();
            RefreshToggleLabels();
            panel.SetActive(false);
        }

        private void SelectScope(int index)
        {
            selectedScope = Mathf.Clamp(index, 0, AimSensitivitySettings.ScopeCount - 1);
            RefreshScopeValues();
        }

        private void SetValue(int channel, float value)
        {
            AimScopeLevel scope = (AimScopeLevel)selectedScope;
            if (channel == 0) AimSensitivitySettings.SetLook(scope, value);
            else if (channel == 1) AimSensitivitySettings.SetAds(scope, value);
            else if (channel == 2) AimSensitivitySettings.SetGyro(scope, value);
            else AimSensitivitySettings.SetFreeLookSensitivity(value);
            UpdateValueLabels();
        }

        private void RefreshScopeValues()
        {
            AimScopeLevel scope = (AimScopeLevel)selectedScope;
            lookSlider.SetValueWithoutNotify(AimSensitivitySettings.Look(scope));
            adsSlider.SetValueWithoutNotify(AimSensitivitySettings.Ads(scope));
            gyroSlider.SetValueWithoutNotify(AimSensitivitySettings.Gyro(scope));
            freeLookSlider.SetValueWithoutNotify(AimSensitivitySettings.FreeLookSensitivity);
            UpdateValueLabels();
        }

        private void UpdateValueLabels()
        {
            if (lookValue != null) lookValue.text = AimSensitivitySettings.Look((AimScopeLevel)selectedScope).ToString("0.00");
            if (adsValue != null) adsValue.text = AimSensitivitySettings.Ads((AimScopeLevel)selectedScope).ToString("0.00");
            if (gyroValue != null) gyroValue.text = AimSensitivitySettings.Gyro((AimScopeLevel)selectedScope).ToString("0.00");
            if (freeLookValue != null) freeLookValue.text = AimSensitivitySettings.FreeLookSensitivity.ToString("0.00");
        }

        private void RefreshToggleLabels()
        {
            scopeGyroButton.GetComponentInChildren<TMP_Text>().text = "SCOPE GYRO: " + (scopeGyro ? "ON" : "OFF");
            invertXButton.GetComponentInChildren<TMP_Text>().text = "INVERT X: " + (invertX ? "ON" : "OFF");
            invertYButton.GetComponentInChildren<TMP_Text>().text = "INVERT Y: " + (invertY ? "ON" : "OFF");
        }

        private TMP_Text MakeText(Transform parent, string value, Vector2 position, Vector2 size, float fontSize)
        {
            GameObject go = new GameObject(value.Replace(" ", "_"), typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            return text;
        }

        private Button MakeButton(Transform parent, string value, Vector2 position, Vector2 size, Vector2 anchor)
        {
            GameObject go = new GameObject(value.Replace(" ", "_"), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.88f, 0.66f, 0.24f, 0.96f);
            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            TMP_Text label = MakeText(go.transform, value, Vector2.zero, size, 22f);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.color = new Color(0.04f, 0.07f, 0.12f);
            return button;
        }

        private Slider MakeSlider(Transform parent, string label, float y, out TMP_Text valueLabel)
        {
            MakeText(parent, label, new Vector2(-230f, y), new Vector2(330f, 42f), 22f);
            valueLabel = MakeText(parent, "1.00", new Vector2(270f, y), new Vector2(100f, 42f), 22f);
            GameObject go = new GameObject(label.Replace(" ", "_") + "_Slider",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Slider));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y - 48f);
            rect.sizeDelta = new Vector2(650f, 34f);
            Image track = go.GetComponent<Image>();
            track.color = new Color(0.12f, 0.19f, 0.29f);

            GameObject fillArea = new GameObject("Fill_Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = new Vector2(8f, 0f);
            fillAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.96f, 0.72f, 0.25f);

            GameObject handleArea = new GameObject("Handle_Slide_Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(32f, 42f);
            Image handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(1f, 0.84f, 0.48f);

            Slider slider = go.GetComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = AimSensitivitySettings.Minimum;
            slider.maxValue = AimSensitivitySettings.Maximum;
            slider.wholeNumbers = false;
            return slider;
        }
    }
}

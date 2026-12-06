using System.Collections.Generic;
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
        private TMP_Dropdown scopeDropdown;
        private TMP_Dropdown gyroModeDropdown;
        private Slider lookSlider;
        private Slider adsSlider;
        private Slider gyroSlider;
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
            root.sizeDelta = new Vector2(850f, 1160f);
            root.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.035f, 0.075f, 0.13f, 0.97f);

            MakeText(panel.transform, "AIM & GYROSCOPE", new Vector2(0f, -35f), new Vector2(760f, 65f), 34f);
            Button close = MakeButton(panel.transform, "CLOSE", new Vector2(345f, -40f),
                new Vector2(120f, 60f), new Vector2(0.5f, 1f));
            close.onClick.AddListener(() => panel.SetActive(false));

            scopeDropdown = MakeDropdown(panel.transform, new Vector2(0f, -145f), ScopeNames);
            scopeDropdown.onValueChanged.AddListener(SelectScope);

            lookSlider = MakeSlider(panel.transform, "CAMERA / LOOK", -260f, out lookValue);
            adsSlider = MakeSlider(panel.transform, "ADS / FIRING", -410f, out adsValue);
            gyroSlider = MakeSlider(panel.transform, "GYROSCOPE", -560f, out gyroValue);

            gyroModeDropdown = MakeDropdown(panel.transform, new Vector2(0f, -700f),
                new[] { "Gyro Off", "Gyro Always On", "Gyro Scope Only" });
            gyroModeDropdown.onValueChanged.AddListener(value =>
                AimSensitivitySettings.SetGyroMode((GyroscopeMode)value));

            scopeGyroButton = MakeButton(panel.transform, "SCOPE GYRO", new Vector2(-230f, -800f),
                new Vector2(230f, 70f), new Vector2(0.5f, 1f));
            scopeGyroButton.onClick.AddListener(() =>
            {
                scopeGyro = !scopeGyro;
                AimSensitivitySettings.SetScopeGyro(scopeGyro);
                RefreshToggleLabels();
            });

            invertXButton = MakeButton(panel.transform, "INVERT X", new Vector2(0f, -800f),
                new Vector2(190f, 70f), new Vector2(0.5f, 1f));
            invertXButton.onClick.AddListener(() =>
            {
                invertX = !invertX;
                AimSensitivitySettings.SetGyroInvert(invertX, invertY);
                RefreshToggleLabels();
            });

            invertYButton = MakeButton(panel.transform, "INVERT Y", new Vector2(230f, -800f),
                new Vector2(190f, 70f), new Vector2(0.5f, 1f));
            invertYButton.onClick.AddListener(() =>
            {
                invertY = !invertY;
                AimSensitivitySettings.SetGyroInvert(invertX, invertY);
                RefreshToggleLabels();
            });

            Button save = MakeButton(panel.transform, "SAVE & APPLY", new Vector2(-150f, -960f),
                new Vector2(260f, 76f), new Vector2(0.5f, 1f));
            save.onClick.AddListener(AimSensitivitySettings.Save);
            Button reset = MakeButton(panel.transform, "RESET DEFAULT", new Vector2(150f, -960f),
                new Vector2(260f, 76f), new Vector2(0.5f, 1f));
            reset.onClick.AddListener(() =>
            {
                AimSensitivitySettings.ResetToDefaults();
                scopeGyro = true; invertX = false; invertY = false;
                gyroModeDropdown.SetValueWithoutNotify(0);
                RefreshScopeValues();
                RefreshToggleLabels();
            });

            scopeGyro = AimSensitivitySettings.ScopeGyroEnabled;
            invertX = AimSensitivitySettings.InvertGyroX;
            invertY = AimSensitivitySettings.InvertGyroY;
            gyroModeDropdown.SetValueWithoutNotify((int)AimSensitivitySettings.GyroMode);
            lookSlider.onValueChanged.AddListener(value => SetValue(0, value));
            adsSlider.onValueChanged.AddListener(value => SetValue(1, value));
            gyroSlider.onValueChanged.AddListener(value => SetValue(2, value));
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
            else AimSensitivitySettings.SetGyro(scope, value);
        }

        private void RefreshScopeValues()
        {
            AimScopeLevel scope = (AimScopeLevel)selectedScope;
            lookSlider.SetValueWithoutNotify(AimSensitivitySettings.Look(scope));
            adsSlider.SetValueWithoutNotify(AimSensitivitySettings.Ads(scope));
            gyroSlider.SetValueWithoutNotify(AimSensitivitySettings.Gyro(scope));
            UpdateValueLabels();
        }

        private void UpdateValueLabels()
        {
            if (lookValue != null) lookValue.text = AimSensitivitySettings.Look((AimScopeLevel)selectedScope).ToString("0.00");
            if (adsValue != null) adsValue.text = AimSensitivitySettings.Ads((AimScopeLevel)selectedScope).ToString("0.00");
            if (gyroValue != null) gyroValue.text = AimSensitivitySettings.Gyro((AimScopeLevel)selectedScope).ToString("0.00");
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

        private TMP_Dropdown MakeDropdown(Transform parent, Vector2 position, string[] options)
        {
            GameObject go = new GameObject("Settings_Selector", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_Dropdown));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(650f, 68f);
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.15f, 0.23f, 0.34f);
            TMP_Dropdown dropdown = go.GetComponent<TMP_Dropdown>();
            dropdown.targetGraphic = image;
            dropdown.captionText = MakeText(go.transform, options[0], new Vector2(0f, -4f), new Vector2(610f, 60f), 22f);
            dropdown.template = null;
            dropdown.AddOptions(new List<string>(options));
            return dropdown;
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
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.22f, 0.32f, 0.44f);
            Slider slider = go.GetComponent<Slider>();
            slider.targetGraphic = image;
            slider.minValue = AimSensitivitySettings.Minimum;
            slider.maxValue = AimSensitivitySettings.Maximum;
            slider.wholeNumbers = false;
            return slider;
        }
    }
}

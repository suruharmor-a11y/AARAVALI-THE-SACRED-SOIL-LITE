using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    [Serializable]
    internal sealed class HudControlLayout
    {
        public string controlId;
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public Vector3 scale;
        public float opacity;
    }

    [Serializable]
    internal sealed class HudLayoutSnapshot
    {
        public List<HudControlLayout> controls = new List<HudControlLayout>();
    }

    /// <summary>Player-owned HUD editor with drag, per-control scale/opacity and three persistent layout slots.</summary>
    public sealed class MobileHudLayoutManager : MonoBehaviour
    {
        private const string PreferencePrefix = "ARAVALI.HUD.Layout.";
        private readonly Dictionary<string, HudControlLayout> defaults = new Dictionary<string, HudControlLayout>();
        private readonly List<HudDraggableControl> controls = new List<HudDraggableControl>();
        private int selectedSlot;
        private HudDraggableControl selected;
        private bool editMode;
        private TMP_Text status;

        private void Start()
        {
            RegisterControls();
            BuildEditorBar();
            LoadLayout(0);
            SetEditMode(false);
        }

        private void RegisterControls()
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            foreach (Button button in buttons)
                Register(button.gameObject);
            MobileVirtualJoystick[] joysticks = GetComponentsInChildren<MobileVirtualJoystick>(true);
            foreach (MobileVirtualJoystick joystick in joysticks)
                Register(joystick.gameObject);
            MobileTouchLookArea[] lookAreas = GetComponentsInChildren<MobileTouchLookArea>(true);
            foreach (MobileTouchLookArea lookArea in lookAreas)
                Register(lookArea.gameObject);
        }

        private void Register(GameObject target)
        {
            RectTransform rect = target.GetComponent<RectTransform>();
            if (rect == null || target.GetComponent<HudDraggableControl>() != null) return;
            HudDraggableControl drag = target.AddComponent<HudDraggableControl>();
            drag.Initialize(this);
            controls.Add(drag);
            defaults[target.name] = Capture(drag);
        }

        private HudControlLayout Capture(HudDraggableControl control)
        {
            Image image = control.GetComponent<Image>();
            return new HudControlLayout
            {
                controlId = control.name,
                anchoredPosition = control.Rect.anchoredPosition,
                sizeDelta = control.Rect.sizeDelta,
                scale = control.Rect.localScale,
                opacity = image != null ? image.color.a : 1f
            };
        }

        private void BuildEditorBar()
        {
            GameObject bar = new GameObject("HUD_Customization_Toolbar",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bar.transform.SetParent(transform, false);
            RectTransform rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(18f, -180f);
            rect.sizeDelta = new Vector2(300f, 420f);
            bar.GetComponent<Image>().color = new Color(0.025f, 0.055f, 0.10f, 0.94f);

            AddButton(bar.transform, "CUSTOMIZE HUD", 0, () => SetEditMode(!editMode));
            AddButton(bar.transform, "LAYOUT SLOT: 1", 1, CycleSlot);
            AddButton(bar.transform, "SAVE LAYOUT", 2, SaveCurrentLayout);
            AddButton(bar.transform, "LOAD LAYOUT", 3, () => LoadLayout(selectedSlot));
            AddButton(bar.transform, "SIZE +", 4, () => AdjustSelected(1.08f, 0f));
            AddButton(bar.transform, "SIZE -", 5, () => AdjustSelected(0.92f, 0f));
            AddButton(bar.transform, "OPACITY +", 6, () => AdjustSelected(1f, 0.08f));
            AddButton(bar.transform, "OPACITY -", 7, () => AdjustSelected(1f, -0.08f));
            AddButton(bar.transform, "RESET DEFAULT", 8, ResetDefaults);
            status = AddButton(bar.transform, "EDIT: OFF", 9, () => { }).GetComponentInChildren<TMP_Text>();
        }

        private Button AddButton(Transform parent, string label, int index, UnityEngine.Events.UnityAction action)
        {
            GameObject go = new GameObject("HUD_Tool_" + index,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -8f - index * 44f);
            rect.sizeDelta = new Vector2(-16f, 38f);
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.82f, 0.62f, 0.25f, 0.96f);
            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            TMP_Text text = textObject.GetComponent<TMP_Text>();
            text.text = label;
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 18f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.04f, 0.07f, 0.12f);
            button.onClick.AddListener(action);
            return button;
        }

        public void Select(HudDraggableControl control) => selected = control;

        public bool IsEditing => editMode;

        private void SetEditMode(bool enabled)
        {
            editMode = enabled;
            foreach (HudDraggableControl control in controls)
            {
                control.SetDraggable(enabled);
                Button button = control.GetComponent<Button>();
                if (button != null) button.interactable = !enabled;
            }
            if (status != null) status.text = enabled ? "EDIT: ON" : "EDIT: OFF";
        }

        private void CycleSlot()
        {
            selectedSlot = (selectedSlot + 1) % 3;
            Button[] buttons = GetComponentsInChildren<Button>(true);
            foreach (Button button in buttons)
                if (button.name == "HUD_Tool_1")
                {
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                    if (label != null) label.text = "LAYOUT SLOT: " + (selectedSlot + 1);
                    break;
                }
        }

        private void AdjustSelected(float scaleFactor, float opacityDelta)
        {
            if (selected == null) return;
            RectTransform rect = selected.Rect;
            rect.localScale = Vector3.ClampMagnitude(rect.localScale * scaleFactor, 3f);
            rect.localScale = new Vector3(
                Mathf.Clamp(rect.localScale.x, 0.45f, 2.5f),
                Mathf.Clamp(rect.localScale.y, 0.45f, 2.5f), 1f);
            Image image = selected.GetComponent<Image>();
            if (image != null)
            {
                Color color = image.color;
                color.a = Mathf.Clamp01(color.a + opacityDelta);
                image.color = color;
            }
        }

        private void SaveCurrentLayout()
        {
            HudLayoutSnapshot snapshot = new HudLayoutSnapshot();
            foreach (HudDraggableControl control in controls)
                snapshot.controls.Add(Capture(control));
            PlayerPrefs.SetString(PreferencePrefix + selectedSlot, JsonUtility.ToJson(snapshot));
            PlayerPrefs.Save();
            if (status != null) status.text = "SAVED SLOT " + (selectedSlot + 1);
        }

        private void LoadLayout(int slot)
        {
            selectedSlot = Mathf.Clamp(slot, 0, 2);
            string json = PlayerPrefs.GetString(PreferencePrefix + selectedSlot, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            HudLayoutSnapshot snapshot = JsonUtility.FromJson<HudLayoutSnapshot>(json);
            if (snapshot == null || snapshot.controls == null) return;
            foreach (HudControlLayout saved in snapshot.controls)
            {
                HudDraggableControl control = controls.Find(item => item.name == saved.controlId);
                if (control == null) continue;
                control.Rect.anchoredPosition = saved.anchoredPosition;
                control.Rect.sizeDelta = saved.sizeDelta;
                control.Rect.localScale = saved.scale;
                Image image = control.GetComponent<Image>();
                if (image != null)
                {
                    Color color = image.color;
                    color.a = Mathf.Clamp01(saved.opacity);
                    image.color = color;
                }
            }
        }

        private void ResetDefaults()
        {
            foreach (HudDraggableControl control in controls)
            {
                if (!defaults.TryGetValue(control.name, out HudControlLayout value)) continue;
                control.Rect.anchoredPosition = value.anchoredPosition;
                control.Rect.sizeDelta = value.sizeDelta;
                control.Rect.localScale = value.scale;
                Image image = control.GetComponent<Image>();
                if (image != null)
                {
                    Color color = image.color;
                    color.a = value.opacity;
                    image.color = color;
                }
            }
            for (int slot = 0; slot < 3; slot++)
                PlayerPrefs.DeleteKey(PreferencePrefix + slot);
            PlayerPrefs.Save();
        }
    }

    public sealed class HudDraggableControl : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        private MobileHudLayoutManager manager;
        private Canvas canvas;
        private bool draggable;
        private Vector2 pointerOffset;
        public RectTransform Rect { get; private set; }

        public void Initialize(MobileHudLayoutManager owner)
        {
            manager = owner;
            Rect = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
        }

        public bool IsDraggable => draggable;
        public void SetDraggable(bool enabled) => draggable = enabled;

        public void OnPointerDown(PointerEventData eventData)
        {
            manager.Select(this);

        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!draggable || canvas == null) return;
            RectTransform parent = Rect.parent as RectTransform;
            if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent, eventData.position, eventData.pressEventCamera, out Vector2 local))
                pointerOffset = Rect.anchoredPosition - (local - AnchorReference(parent));
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!draggable || canvas == null) return;
            RectTransform parent = Rect.parent as RectTransform;
            if (parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            Rect.anchoredPosition = local - AnchorReference(parent) + pointerOffset;
        }

        private Vector2 AnchorReference(RectTransform parent)
        {
            Vector2 anchor = (Rect.anchorMin + Rect.anchorMax) * 0.5f;
            return parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
        }
    }
}

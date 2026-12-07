#if UNITY_EDITOR
using Aaravali.Lite.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Aaravali.Lite.Editor
{
    /// <summary>Generates the shared lobby UI used by Relay and direct-IP sessions.</summary>
    public static class AaravaliLobbySceneBuilder
    {
        private const string CanvasName = "AARAVALI_LOBBY_CANVAS";

        public static void BuildLobbyScene()
        {
            GameObject old = GameObject.Find(CanvasName);
            if (old != null) Object.DestroyImmediate(old);
            EnsureEventSystem();

            GameObject canvasObject = new GameObject(CanvasName,
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panel = new GameObject("Lobby_Panel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(900f, 1100f);
            panel.GetComponent<Image>().color = new Color(0.025f, 0.065f, 0.12f, 0.96f);

            TMP_Text title = CreateText(panel.transform, "Lobby_Title",
                "AARAVALI LOBBY", new Vector2(0f, 320f), new Vector2(820f, 140f),
                42f, new Color(0.96f, 0.78f, 0.32f));
            TMP_Text status = CreateText(panel.transform, "Lobby_Status",
                "Waiting for host connection...", new Vector2(0f, 100f),
                new Vector2(800f, 220f), 28f, Color.white);
            Button start = CreateButton(panel.transform, "Start_Battle_Button",
                "START BATTLE", new Vector2(0f, -120f));
            Button leave = CreateButton(panel.transform, "Leave_Lobby_Button",
                "LEAVE LOBBY", new Vector2(0f, -260f));

            LobbySceneUI controller = panel.AddComponent<LobbySceneUI>();
            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("titleLabel").objectReferenceValue = title;
            serialized.FindProperty("statusLabel").objectReferenceValue = status;
            serialized.FindProperty("startBattleButton").objectReferenceValue = start;
            serialized.FindProperty("leaveButton").objectReferenceValue = leave;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject eventObject = new GameObject("Aaravali_Lobby_EventSystem",
                typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static TMP_Text CreateText(Transform parent, string name, string value,
            Vector2 position, Vector2 size, float fontSize, Color color)
        {
            GameObject textObject = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            TMP_Text text = textObject.GetComponent<TMP_Text>();
            TMP_Settings.LoadDefaultSettings();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position)
        {
            GameObject root = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(680f, 100f);
            rect.anchoredPosition = position;
            Image image = root.GetComponent<Image>();
            image.color = new Color(0.72f, 0.52f, 0.16f, 1f);
            Button button = root.GetComponent<Button>();
            button.targetGraphic = image;
            TMP_Text text = CreateText(root.transform, "Label", label,
                Vector2.zero, new Vector2(650f, 90f), 30f, new Color(0.04f, 0.07f, 0.12f));
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }
    }
}
#endif
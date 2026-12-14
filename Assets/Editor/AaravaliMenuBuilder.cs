#if UNITY_EDITOR
using Aaravali.Lite.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using Aaravali.Lite.Gameplay;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aaravali.Lite.Editor
{
    /// <summary>Builds an Inspector-wired landscape online main menu using UGUI and TextMeshPro.</summary>
    public static class AaravaliMenuBuilder
    {
        private const string CanvasName = "AARAVALI_ONLINE_MENU_CANVAS";

        [MenuItem("Aaravali/Build Online Main Menu")]
        public static void BuildOnlineMainMenu()
        {
            AaravaliWorldBuilder.EnsureNetworkingBootstrap();

            GameObject old = GameObject.Find(CanvasName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            EnsureEventSystem();

            GameObject canvasObject = new GameObject(CanvasName,
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Build Aaravali online menu");

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panel = CreatePanel(canvasObject.transform, "Main_Menu_Panel",
                new Vector2(1700f, 1000f), new Color(0.025f, 0.065f, 0.12f, 0.96f));

            CreateText(panel.transform, "Game_Title",
                "AARAVALI\nTHE SACRED SOIL", new Vector2(0f, 760f),
                new Vector2(780f, 150f), 58f, new Color(0.96f, 0.78f, 0.32f));

            CreateText(panel.transform, "Match_Mode_Header", "SELECT BATTLE ROYALE MODE", new Vector2(0f, 660f),
                new Vector2(780f, 45f), 24f, Color.white);
            OnlineLobbyUI controller = panel.AddComponent<OnlineLobbyUI>();
            Button soloMode = CreateCompactButton(panel.transform, "Mode_Solo", "SOLO", new Vector2(-230f, 595f));
            Button duoMode = CreateCompactButton(panel.transform, "Mode_Duo", "DUO", new Vector2(0f, 595f));
            Button squadMode = CreateCompactButton(panel.transform, "Mode_Squad", "SQUAD", new Vector2(230f, 595f));
            UnityEventTools.AddIntPersistentListener(soloMode.onClick, controller.SelectGameMode, 0);
            UnityEventTools.AddIntPersistentListener(duoMode.onClick, controller.SelectGameMode, 1);
            UnityEventTools.AddIntPersistentListener(squadMode.onClick, controller.SelectGameMode, 2);

            TMP_InputField displayName = CreateInput(panel.transform, "Player_Name_Input",
                "PLAYER NAME", new Vector2(0f, 480f));
            Button create = CreateButton(panel.transform, "Create_Room_Button",
                "CREATE RELAY ROOM", new Vector2(0f, 380f));
            Button quickJoin = CreateButton(panel.transform, "Quick_Join_Button",
                "QUICK JOIN RELAY", new Vector2(0f, 280f));
            TMP_InputField lobbyCode = CreateInput(panel.transform, "Lobby_Code_Input",
                "ENTER FRIEND ROOM CODE", new Vector2(0f, 180f));
            Button joinCode = CreateButton(panel.transform, "Join_Code_Button",
                "JOIN RELAY CODE", new Vector2(0f, 80f));
            Button matchmake = CreateButton(panel.transform, "Matchmake_Button",
                "FIND DEDICATED MATCH", new Vector2(0f, -20f));
            Button cancelMatchmaking = CreateButton(panel.transform, "Cancel_Matchmaking_Button",
                "CANCEL SEARCH", new Vector2(0f, -120f));
            TMP_Text status = CreateText(panel.transform, "Online_Status",
                "CONNECTING TO ONLINE SERVICES...", new Vector2(0f, -650f),
                new Vector2(760f, 100f), 24f, Color.white);

            TMP_InputField directIpAddress = CreateInput(panel.transform, "Direct_IP_Address_Input",
                "DIRECT IPv4 ADDRESS (e.g. 192.168.1.20)", new Vector2(0f, -220f));
            TMP_InputField directIpPort = CreateInput(panel.transform, "Direct_IP_Port_Input",
                "UDP PORT (DEFAULT 7777)", new Vector2(0f, -320f));
            Button directIpHost = CreateButton(panel.transform, "Direct_IP_Host_Button",
                "HOST DIRECT-IP GAME", new Vector2(0f, -420f));
            Button directIpJoin = CreateButton(panel.transform, "Direct_IP_Join_Button",
                "JOIN DIRECT-IP GAME", new Vector2(0f, -520f));

            Button leave = CreateButton(panel.transform, "Leave_Room_Button",
                "LEAVE ROOM", new Vector2(0f, -810f));

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("displayNameInput").objectReferenceValue = displayName;
            serialized.FindProperty("lobbyCodeInput").objectReferenceValue = lobbyCode;
            serialized.FindProperty("directIpAddressInput").objectReferenceValue = directIpAddress;
            serialized.FindProperty("directIpPortInput").objectReferenceValue = directIpPort;
            serialized.FindProperty("statusLabel").objectReferenceValue = status;
            serialized.FindProperty("createButton").objectReferenceValue = create;
            serialized.FindProperty("quickJoinButton").objectReferenceValue = quickJoin;
            serialized.FindProperty("joinCodeButton").objectReferenceValue = joinCode;
            serialized.FindProperty("leaveButton").objectReferenceValue = leave;
            serialized.FindProperty("matchmakeButton").objectReferenceValue = matchmake;
            serialized.FindProperty("cancelMatchmakingButton").objectReferenceValue = cancelMatchmaking;
            serialized.FindProperty("directIpHostButton").objectReferenceValue = directIpHost;
            serialized.FindProperty("directIpJoinButton").objectReferenceValue = directIpJoin;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ApplyLandscapeLayout(panel.transform);
            Camera menuCamera = Object.FindFirstObjectByType<Camera>();
            if (menuCamera != null)
            {
                menuCamera.clearFlags = CameraClearFlags.SolidColor;
                menuCamera.backgroundColor = new Color(0.012f, 0.025f, 0.05f, 1f);
            }

            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = canvasObject;
            Debug.Log("Aaravali online menu created with Relay and direct IPv4 host/join controls. Save the scene and run the One-Click setup.");
        }

        private static void ApplyLandscapeLayout(Transform panel)
        {
            foreach (Transform child in panel)
            {
                RectTransform rect = child as RectTransform;
                if (rect == null) continue;
                string name = child.name;
                Vector2 position;
                Vector2 size = rect.sizeDelta;
                switch (name)
                {
                    case "Game_Title": position = new Vector2(0f, 420f); size = new Vector2(900f, 145f); break;
                    case "Match_Mode_Header": position = new Vector2(-430f, 335f); size = new Vector2(760f, 45f); break;
                    case "Mode_Solo": position = new Vector2(-660f, 270f); break;
                    case "Mode_Duo": position = new Vector2(-430f, 270f); break;
                    case "Mode_Squad": position = new Vector2(-200f, 270f); break;
                    case "Player_Name_Input": position = new Vector2(-430f, 165f); break;
                    case "Create_Room_Button": position = new Vector2(-430f, 65f); break;
                    case "Quick_Join_Button": position = new Vector2(-430f, -35f); break;
                    case "Leave_Room_Button": position = new Vector2(-430f, -365f); break;
                    case "Lobby_Code_Input": position = new Vector2(430f, 270f); break;
                    case "Join_Code_Button": position = new Vector2(430f, 175f); break;
                    case "Matchmake_Button": position = new Vector2(430f, 80f); break;
                    case "Cancel_Matchmaking_Button": position = new Vector2(430f, -15f); break;
                    case "Direct_IP_Address_Input": position = new Vector2(430f, -110f); break;
                    case "Direct_IP_Port_Input": position = new Vector2(430f, -195f); break;
                    case "Direct_IP_Host_Button": position = new Vector2(200f, -285f); break;
                    case "Direct_IP_Join_Button": position = new Vector2(660f, -285f); break;
                    case "Online_Status": position = new Vector2(0f, -455f); size = new Vector2(1500f, 55f); break;
                    default: continue;
                }
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject eventObject = new GameObject("Aaravali_EventSystem",
                typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventObject, "Create Aaravali EventSystem");
            InputSystemUIInputModule input = eventObject.GetComponent<InputSystemUIInputModule>();
            InputActionAsset actions = LoadOrCreateUIActions();
            input.actionsAsset = actions;
            input.point = InputActionReference.Create(actions.FindAction("UI/Point"));
            input.leftClick = InputActionReference.Create(actions.FindAction("UI/Click"));
            input.move = InputActionReference.Create(actions.FindAction("UI/Navigate"));
            input.submit = InputActionReference.Create(actions.FindAction("UI/Submit"));
            input.cancel = InputActionReference.Create(actions.FindAction("UI/Cancel"));
        }

        private static InputActionAsset LoadOrCreateUIActions()
        {
            const string assetPath = "Assets/Generated/AaravaliUIInputActions.asset";
            InputActionAsset existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder("Assets/Generated"))
                AssetDatabase.CreateFolder("Assets", "Generated");

            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap map = new InputActionMap("UI");

            InputAction point = map.AddAction("Point", InputActionType.PassThrough, "<Pointer>/position");
            point.AddBinding("<Touchscreen>/primaryTouch/position");
            InputAction click = map.AddAction("Click", InputActionType.PassThrough, "<Pointer>/press");
            click.AddBinding("<Touchscreen>/primaryTouch/press");
            InputAction navigate = map.AddAction("Navigate", InputActionType.Value);
            navigate.expectedControlType = "Vector2";
            navigate.AddBinding("<Gamepad>/leftStick");
            navigate.AddBinding("<Keyboard>/arrow");
            InputAction submit = map.AddAction("Submit", InputActionType.Button);
            submit.AddBinding("<Keyboard>/enter");
            submit.AddBinding("<Gamepad>/buttonSouth");
            InputAction cancel = map.AddAction("Cancel", InputActionType.Button);
            cancel.AddBinding("<Keyboard>/escape");
            cancel.AddBinding("<Gamepad>/buttonEast");

            asset.AddActionMap(map);
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = color;
            return panel;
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

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = ResolveDefaultFontAsset();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static TMP_FontAsset ResolveDefaultFontAsset()
        {
            // TMP Settings is optional; its defaultFontAsset getter throws if the
            // settings resource is absent. Resolve a font asset directly instead.
            string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
            if (guids.Length == 0)
                guids = AssetDatabase.FindAssets("t:TMP_FontAsset");

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                if (font != null)
                    return font;
            }

            const string essentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            if (System.IO.File.Exists(essentialsPackage))
            {
                AssetDatabase.ImportPackage(essentialsPackage, false);
                AssetDatabase.Refresh();
                string[] importedGuids = AssetDatabase.FindAssets("t:TMP_FontAsset");
                foreach (string guid in importedGuids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    TMP_FontAsset importedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                    if (importedFont != null)
                        return importedFont;
                }
            }

            throw new System.InvalidOperationException(
                "TextMeshPro Essential Resources are not available yet. Unity has attempted the package import if it was present. Wait for import to finish, then run ONE-CLICK again. If it still fails, use Window > TextMeshPro > Import TMP Essential Resources.");
        }

        private static TMP_InputField CreateInput(Transform parent, string name, string placeholder,
            Vector2 position)
        {
            GameObject root = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(680f, 100f);
            rootRect.anchoredPosition = position;
            Image background = root.GetComponent<Image>();
            background.color = new Color(0.08f, 0.14f, 0.22f, 1f);

            GameObject viewportObject = new GameObject("Text_Viewport",
                typeof(RectTransform), typeof(RectMask2D));
            viewportObject.transform.SetParent(root.transform, false);
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(22f, 8f);
            viewport.offsetMax = new Vector2(-22f, -8f);

            TMP_Text text = CreateText(viewport, "Input_Text", string.Empty,
                Vector2.zero, new Vector2(620f, 80f), 28f, Color.white);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            text.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text placeholderText = CreateText(viewport, "Placeholder", placeholder,
                Vector2.zero, new Vector2(620f, 80f), 26f, new Color(0.68f, 0.74f, 0.82f));
            RectTransform placeholderRect = placeholderText.rectTransform;
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = Vector2.zero;
            placeholderRect.offsetMax = Vector2.zero;
            placeholderText.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_InputField input = root.GetComponent<TMP_InputField>();
            input.textViewport = viewport;
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.targetGraphic = background;
            input.contentType = TMP_InputField.ContentType.Standard;
            return input;
        }

        private static Button CreateCompactButton(Transform parent, string name, string label, Vector2 position)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = new Vector2(210f, 62f); rect.anchoredPosition = position;
            Image image = root.GetComponent<Image>(); image.color = new Color(0.76f, 0.56f, 0.19f, 1f);
            Button button = root.GetComponent<Button>(); button.targetGraphic = image;
            TMP_Text text = CreateText(root.transform, "Label", label, Vector2.zero, new Vector2(200f, 56f), 22f, new Color(0.04f, 0.07f, 0.1f));
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one; text.rectTransform.offsetMin = Vector2.zero; text.rectTransform.offsetMax = Vector2.zero;
            return button;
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

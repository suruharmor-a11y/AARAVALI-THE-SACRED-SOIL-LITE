#if UNITY_EDITOR
using Aaravali.Lite.UI;
using Aaravali.Lite.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aaravali.Lite.Editor
{
    /// <summary>Generates a landscape gameplay HUD and touch control layout with persistent button wiring.</summary>
    public static class AaravaliGameplayUIBuilder
    {
        private const string CanvasName = "AARAVALI_GAMEPLAY_UI_CANVAS";

        [MenuItem("Aaravali/Build Mobile Gameplay HUD")]
        public static void BuildGameplayHud()
        {
            GameObject old = GameObject.Find(CanvasName);
            if (old != null) Undo.DestroyObjectImmediate(old);
            EnsureEventSystem();

            GameObject canvasObject = new GameObject(CanvasName,
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Build Aaravali mobile gameplay HUD");

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            TMP_Text phase = CreateText(canvasObject.transform, "Match_Phase",
                "WAITING FOR PLAYERS", new Vector2(0f, -70f), new Vector2(700f, 70f), 30f, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            TMP_Text alive = CreateText(canvasObject.transform, "Alive_Count",
                "ALIVE: --", new Vector2(40f, -70f), new Vector2(250f, 70f), 28f, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            TMP_Text countdown = CreateText(canvasObject.transform, "Match_Countdown",
                "", new Vector2(0f, -155f), new Vector2(300f, 90f), 46f,
                new Color(0.98f, 0.78f, 0.30f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            TMP_Text winner = CreateText(canvasObject.transform, "Match_Winner",
                "", new Vector2(0f, -250f), new Vector2(800f, 100f), 38f,
                new Color(0.98f, 0.78f, 0.30f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            TMP_Text health = CreateText(canvasObject.transform, "Health_Value",
                "HP: --", new Vector2(40f, 80f), new Vector2(210f, 60f), 28f, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f));
            TMP_Text armor = CreateText(canvasObject.transform, "Armor_Value",
                "ARMOR: --", new Vector2(40f, 145f), new Vector2(250f, 60f), 26f,
                new Color(0.55f, 0.82f, 0.95f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            TMP_Text ammo = CreateText(canvasObject.transform, "Ammo_Value",
                "AMMO: --", new Vector2(-40f, 80f), new Vector2(280f, 60f), 28f, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f));
            TMP_Text kills = CreateText(canvasObject.transform, "Kills_Value",
                "KILLS: --", new Vector2(-40f, 145f), new Vector2(220f, 60f), 26f,
                new Color(0.98f, 0.78f, 0.30f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            TMP_Text weapon = CreateText(canvasObject.transform, "Weapon_Value",
                "WEAPON: --", new Vector2(-40f, 210f), new Vector2(300f, 60f), 24f,
                new Color(0.98f, 0.78f, 0.30f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            TMP_Text squad = CreateText(canvasObject.transform, "Squad_Value",
                "SQUAD: --", new Vector2(40f, -145f), new Vector2(250f, 55f), 23f, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f));
            TMP_Text placement = CreateText(canvasObject.transform, "Placement_Value",
                "PLACE: --", new Vector2(40f, -200f), new Vector2(250f, 55f), 23f,
                new Color(0.98f, 0.78f, 0.30f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            BattleRoyaleHUD hud = canvasObject.AddComponent<BattleRoyaleHUD>();
            canvasObject.AddComponent<VictoryScorecardUI>();
            var hudSerialized = new SerializedObject(hud);
            hudSerialized.FindProperty("phaseLabel").objectReferenceValue = phase;
            hudSerialized.FindProperty("aliveLabel").objectReferenceValue = alive;
            hudSerialized.FindProperty("countdownLabel").objectReferenceValue = countdown;
            hudSerialized.FindProperty("winnerLabel").objectReferenceValue = winner;
            hudSerialized.FindProperty("healthLabel").objectReferenceValue = health;
            hudSerialized.FindProperty("armorLabel").objectReferenceValue = armor;
            hudSerialized.FindProperty("ammoLabel").objectReferenceValue = ammo;
            hudSerialized.FindProperty("weaponLabel").objectReferenceValue = weapon;
            hudSerialized.FindProperty("killsLabel").objectReferenceValue = kills;
            hudSerialized.FindProperty("squadLabel").objectReferenceValue = squad;
            hudSerialized.FindProperty("placementLabel").objectReferenceValue = placement;
            hudSerialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject minimapFrame = CreateImage(canvasObject.transform, "BattleRoyale_Minimap_Frame",
                new Color(0.025f, 0.055f, 0.09f, 0.88f), new Vector2(-35f, -35f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(270f, 270f));
            minimapFrame.GetComponent<Image>().raycastTarget = false;
            GameObject minimapImageObject = new GameObject("Minimap_World_Render",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            minimapImageObject.transform.SetParent(minimapFrame.transform, false);
            RectTransform minimapRect = minimapImageObject.GetComponent<RectTransform>();
            minimapRect.anchorMin = new Vector2(0.035f, 0.035f);
            minimapRect.anchorMax = new Vector2(0.965f, 0.965f);
            minimapRect.pivot = new Vector2(0.5f, 0.5f);
            minimapRect.anchoredPosition = Vector2.zero;
            minimapRect.sizeDelta = Vector2.zero;
            RawImage minimapImage = minimapImageObject.GetComponent<RawImage>();
            minimapImage.color = Color.white;
            minimapImage.raycastTarget = false;

            TMP_Text playerMapMarker = CreateText(minimapImageObject.transform, "Minimap_Local_Player",
                "▲", Vector2.zero, new Vector2(32f, 32f), 26f,
                new Color(0.25f, 0.88f, 1f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            playerMapMarker.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            playerMapMarker.raycastTarget = false;
            RectTransform playerMapMarkerRect = playerMapMarker.rectTransform;

            BattleRoyaleMinimap minimap = canvasObject.AddComponent<BattleRoyaleMinimap>();
            var minimapSerialized = new SerializedObject(minimap);
            minimapSerialized.FindProperty("mapImage").objectReferenceValue = minimapImage;
            minimapSerialized.FindProperty("markerRoot").objectReferenceValue = minimapRect;
            minimapSerialized.FindProperty("playerMarker").objectReferenceValue = playerMapMarkerRect;
            minimapSerialized.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text minimapNorth = CreateText(minimapFrame.transform, "Minimap_North_Label",
                "N", new Vector2(0f, -3f), new Vector2(30f, 28f), 18f, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            minimapNorth.raycastTarget = false;

            GameObject touchArea = CreateImage(canvasObject.transform, "Touch_Look_Area",
                new Color(1f, 1f, 1f, 0.015f), Vector2.zero, new Vector2(0.46f, 0f),
                new Vector2(1f, 0.72f), new Vector2(0.5f, 0f), Vector2.zero);
            touchArea.AddComponent<MobileTouchLookArea>();

            GameObject joystick = CreateImage(canvasObject.transform, "Movement_Joystick",
                new Color(0.12f, 0.18f, 0.26f, 0.72f), new Vector2(165f, 230f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(250f, 250f));
            GameObject handle = CreateImage(joystick.transform, "Joystick_Handle",
                new Color(0.92f, 0.72f, 0.30f, 0.88f), Vector2.zero,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(105f, 105f));
            MobileVirtualJoystick virtualJoystick = joystick.AddComponent<MobileVirtualJoystick>();
            var joystickSerialized = new SerializedObject(virtualJoystick);
            joystickSerialized.FindProperty("background").objectReferenceValue = joystick.GetComponent<RectTransform>();
            joystickSerialized.FindProperty("handle").objectReferenceValue = handle.GetComponent<RectTransform>();
            joystickSerialized.ApplyModifiedPropertiesWithoutUndo();

            MobileCombatInput combat = canvasObject.AddComponent<MobileCombatInput>();
            MobileLootPickupInput loot = canvasObject.AddComponent<MobileLootPickupInput>();
            MobileJumpInputRouter jump = canvasObject.AddComponent<MobileJumpInputRouter>();
            MobileAimInput aim = canvasObject.AddComponent<MobileAimInput>();
            MobileStanceInputRouter stance = canvasObject.AddComponent<MobileStanceInputRouter>();
            MobileVehicleInput vehicleInput = canvasObject.AddComponent<MobileVehicleInput>();
            MobileInteractInput interactInput = canvasObject.AddComponent<MobileInteractInput>();
            MobileFireButtonSettings fireSettings = canvasObject.AddComponent<MobileFireButtonSettings>();
            var aimSerialized = new SerializedObject(aim);
            aimSerialized.FindProperty("toggleAim").boolValue = true;
            aimSerialized.ApplyModifiedPropertiesWithoutUndo();
            canvasObject.AddComponent<AimSensitivitySettingsBridge>();
            canvasObject.AddComponent<AimSensitivityPanel>();
            canvasObject.AddComponent<MobileHudLayoutManager>();

            Button fireButton = CreateButton(canvasObject.transform, "Fire_Button", "FIRE",
                new Vector2(-170f, 250f), new Vector2(185f, 185f), new Vector2(1f, 0f));
            Button fireLeftButton = CreateButton(canvasObject.transform, "Fire_Left_Button", "LEFT FIRE",
                new Vector2(390f, 260f), new Vector2(165f, 130f), new Vector2(0f, 0f));
            Button fireModeButton = CreateButton(canvasObject.transform, "Fire_Mode_Button", "FIRE: HOLD",
                new Vector2(-390f, 1140f), new Vector2(210f, 90f), new Vector2(1f, 0f));
            fireButton.gameObject.AddComponent<MobileFireButtonInput>().Configure(combat, fireSettings);
            fireLeftButton.gameObject.AddComponent<MobileFireButtonInput>().Configure(combat, fireSettings);
            Button interactButton = CreateButton(canvasObject.transform, "Interact_Button", "INTERACT",
                new Vector2(-390f, 1030f), new Vector2(210f, 95f), new Vector2(1f, 0f));
            Button reloadButton = CreateButton(canvasObject.transform, "Reload_Button", "RELOAD",
                new Vector2(-170f, 455f), new Vector2(170f, 110f), new Vector2(1f, 0f));
            Button pickupButton = CreateButton(canvasObject.transform, "Pickup_Button", "PICK UP",
                new Vector2(-390f, 250f), new Vector2(170f, 110f), new Vector2(1f, 0f));
            Button jumpButton = CreateButton(canvasObject.transform, "Jump_Button", "JUMP",
                new Vector2(-390f, 455f), new Vector2(170f, 110f), new Vector2(1f, 0f));
            Button weaponButton = CreateButton(canvasObject.transform, "Weapon_Switch_Button", "NEXT WEAPON",
                new Vector2(-390f, 600f), new Vector2(210f, 100f), new Vector2(1f, 0f));
            Button aimButton = CreateButton(canvasObject.transform, "Aim_Toggle_Button", "AIM / SCOPE",
                new Vector2(-170f, 600f), new Vector2(185f, 110f), new Vector2(1f, 0f));
            Button opticButton = CreateButton(canvasObject.transform, "Optic_Cycle_Button", "NEXT OPTIC",
                new Vector2(-390f, 745f), new Vector2(210f, 100f), new Vector2(1f, 0f));
            Button sprintButton = CreateButton(canvasObject.transform, "Sprint_Button", "SPRINT",
                new Vector2(165f, 500f), new Vector2(155f, 95f), new Vector2(0f, 0f));
            Button autoSprintButton = CreateButton(canvasObject.transform, "Auto_Sprint_Button", "AUTO RUN",
                new Vector2(340f, 500f), new Vector2(155f, 95f), new Vector2(0f, 0f));
            Button crouchButton = CreateButton(canvasObject.transform, "Crouch_Button", "CROUCH",
                new Vector2(340f, 610f), new Vector2(155f, 95f), new Vector2(0f, 0f));
            Button proneButton = CreateButton(canvasObject.transform, "Prone_Button", "PRONE",
                new Vector2(165f, 610f), new Vector2(155f, 95f), new Vector2(0f, 0f));
            Button peekLeftButton = CreateButton(canvasObject.transform, "Peek_Left_Button", "PEEK L",
                new Vector2(-600f, 500f), new Vector2(145f, 90f), new Vector2(1f, 0f));
            Button peekRightButton = CreateButton(canvasObject.transform, "Peek_Right_Button", "PEEK R",
                new Vector2(-440f, 500f), new Vector2(145f, 90f), new Vector2(1f, 0f));
            Button eyeButton = CreateButton(canvasObject.transform, "Free_Look_Button", "EYE LOOK",
                new Vector2(-600f, 610f), new Vector2(145f, 90f), new Vector2(1f, 0f));
            Button vehicleButton = CreateButton(canvasObject.transform, "Vehicle_Enter_Exit_Button", "ENTER / EXIT",
                new Vector2(-390f, 890f), new Vector2(210f, 95f), new Vector2(1f, 0f));
            Button vehicleForward = CreateButton(canvasObject.transform, "Vehicle_Forward_Button", "DRIVE",
                new Vector2(165f, 730f), new Vector2(150f, 95f), new Vector2(0f, 0f));
            Button vehicleReverse = CreateButton(canvasObject.transform, "Vehicle_Reverse_Button", "REVERSE",
                new Vector2(165f, 835f), new Vector2(150f, 95f), new Vector2(0f, 0f));
            Button vehicleLeft = CreateButton(canvasObject.transform, "Vehicle_Left_Button", "LEFT",
                new Vector2(0f, 730f), new Vector2(150f, 95f), new Vector2(0f, 0f));
            Button vehicleRight = CreateButton(canvasObject.transform, "Vehicle_Right_Button", "RIGHT",
                new Vector2(330f, 730f), new Vector2(150f, 95f), new Vector2(0f, 0f));
            vehicleForward.gameObject.AddComponent<MobileVehicleHoldButton>().Configure(vehicleInput, VehicleHoldAxis.Forward);
            vehicleReverse.gameObject.AddComponent<MobileVehicleHoldButton>().Configure(vehicleInput, VehicleHoldAxis.Reverse);
            vehicleLeft.gameObject.AddComponent<MobileVehicleHoldButton>().Configure(vehicleInput, VehicleHoldAxis.Left);
            vehicleRight.gameObject.AddComponent<MobileVehicleHoldButton>().Configure(vehicleInput, VehicleHoldAxis.Right);

            UnityEventTools.AddPersistentListener(fireModeButton.onClick, fireSettings.ToggleMode);
            UnityEventTools.AddPersistentListener(interactButton.onClick, interactInput.InteractPressed);
            UnityEventTools.AddPersistentListener(reloadButton.onClick, combat.ReloadPressed);
            UnityEventTools.AddPersistentListener(pickupButton.onClick, loot.PickupPressed);
            UnityEventTools.AddPersistentListener(jumpButton.onClick, jump.JumpPressed);
            UnityEventTools.AddPersistentListener(weaponButton.onClick, combat.NextWeaponPressed);
            UnityEventTools.AddPersistentListener(aimButton.onClick, aim.AimPressed);
            UnityEventTools.AddPersistentListener(opticButton.onClick, aim.NextScopePressed);
            UnityEventTools.AddPersistentListener(sprintButton.onClick, stance.SprintToggle);
            UnityEventTools.AddPersistentListener(autoSprintButton.onClick, stance.AutoSprintToggle);
            UnityEventTools.AddPersistentListener(crouchButton.onClick, stance.CrouchToggle);
            UnityEventTools.AddPersistentListener(proneButton.onClick, stance.ProneToggle);
            UnityEventTools.AddPersistentListener(peekLeftButton.onClick, stance.PeekLeft);
            UnityEventTools.AddPersistentListener(peekRightButton.onClick, stance.PeekRight);
            UnityEventTools.AddPersistentListener(eyeButton.onClick, stance.FreeLookToggle);
            UnityEventTools.AddPersistentListener(vehicleButton.onClick, vehicleInput.EnterExitPressed);

            // Bottom-anchored touch controls were authored for a portrait canvas.
            // Compress their upward offsets for landscape while preserving their anchors and hit areas.
            foreach (Transform child in canvasObject.transform)
            {
                RectTransform controlRect = child as RectTransform;
                if (controlRect != null && controlRect.anchorMin.y == 0f && controlRect.anchorMax.y == 0f)
                    controlRect.anchoredPosition = new Vector2(controlRect.anchoredPosition.x, controlRect.anchoredPosition.y * 0.6f);
            }

            EditorUtility.SetDirty(canvasObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = canvasObject;
            Debug.Log("Aaravali mobile gameplay HUD generated. Save the gameplay scene and test the control layout on a phone aspect ratio.");
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject eventObject = new GameObject("Aaravali_Gameplay_EventSystem",
                typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventObject, "Create Aaravali gameplay EventSystem");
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

        private static TMP_Text CreateText(Transform parent, string name, string value,
            Vector2 position, Vector2 size, float fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            TMP_Settings.LoadDefaultSettings();
            text.text = value;
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static GameObject CreateImage(Transform parent, string name, Color color,
            Vector2 position, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return go;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            Vector2 position, Vector2 size, Vector2 anchor)
        {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.78f, 0.59f, 0.22f, 0.92f);
            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;

            TMP_Text text = CreateText(go.transform, "Label", label, Vector2.zero,
                size - new Vector2(12f, 12f), 27f, new Color(0.04f, 0.07f, 0.12f),
                Vector2.zero, Vector2.one);
            text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return button;
        }
    }
}
#endif

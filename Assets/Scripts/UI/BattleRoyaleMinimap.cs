using System.Collections.Generic;
using Aaravali.Lite.Gameplay;
using Aaravali.Lite.Network;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>
    /// Local-only north-up minimap. A lightweight top-down camera renders the world;
    /// objective markers are positioned from replicated server-owned objective state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleRoyaleMinimap : MonoBehaviour
    {
        [SerializeField] private RawImage mapImage;
        [SerializeField] private RectTransform markerRoot;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField, Min(40f)] private float orthographicSize = 150f;
        [SerializeField, Min(50f)] private float cameraHeight = 280f;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.10f;

        private Camera mapCamera;
        private RenderTexture mapTexture;
        private NetworkObject localPlayer;
        private MissionObjectiveController[] objectives;
        private readonly List<RectTransform> objectiveMarkers = new();
        private float nextRefresh;
        private float nextObjectiveScan;

        private void Start()
        {
            orthographicSize = Mathf.Clamp(orthographicSize, 40f, 500f);
            cameraHeight = Mathf.Clamp(cameraHeight, 50f, 600f);
            refreshInterval = Mathf.Clamp(refreshInterval, 0.05f, 0.5f);
            if (mapImage == null || markerRoot == null)
            {
                Debug.LogWarning("[Minimap] Map image or marker root is not assigned.");
                enabled = false;
                return;
            }

            mapTexture = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32)
            {
                name = "Aaravali_Local_Minimap",
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            mapTexture.Create();
            mapImage.texture = mapTexture;
            mapImage.color = Color.white;
            mapImage.raycastTarget = false;

            GameObject cameraObject = new GameObject("Aaravali_Local_Minimap_Camera");
            cameraObject.transform.SetParent(transform, false);
            mapCamera = cameraObject.AddComponent<Camera>();
            mapCamera.targetTexture = mapTexture;
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = orthographicSize;
            mapCamera.aspect = 1f;
            mapCamera.nearClipPlane = 0.3f;
            mapCamera.farClipPlane = 650f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.035f, 0.075f, 0.12f, 1f);
            mapCamera.cullingMask = ~(1 << 5); // Do not render Screen Space UI into its own texture.
            mapCamera.allowHDR = false;
            mapCamera.allowMSAA = false;
            // The minimap only needs a fresh world image at refreshInterval (10 Hz by
            // default). Disable automatic per-frame rendering and render on demand below.
            mapCamera.enabled = false;
            mapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (playerMarker != null)
            {
                playerMarker.anchorMin = playerMarker.anchorMax = new Vector2(0.5f, 0.5f);
                playerMarker.anchoredPosition = Vector2.zero;
            }
            RefreshObjectives();
        }

        private void Update()
        {
            if (mapCamera == null || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + refreshInterval;

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening &&
                NetworkManager.Singleton.LocalClient != null)
            {
                NetworkObject candidate = NetworkManager.Singleton.LocalClient.PlayerObject;
                if (candidate != null && candidate.IsSpawned) localPlayer = candidate;
            }

            Vector3 focus = localPlayer != null && localPlayer.IsSpawned
                ? localPlayer.transform.position
                : new Vector3(600f, 0f, 600f);
            mapCamera.transform.position = new Vector3(focus.x, focus.y + cameraHeight, focus.z);
            mapCamera.Render();

            if (localPlayer != null && localPlayer.IsSpawned && playerMarker != null)
                playerMarker.localRotation = Quaternion.Euler(0f, 0f, -localPlayer.transform.eulerAngles.y);

            if (Time.unscaledTime >= nextObjectiveScan)
            {
                nextObjectiveScan = Time.unscaledTime + 2f;
                RefreshObjectives();
            }
            UpdateObjectiveMarkers();
        }

        private void RefreshObjectives()
        {
            objectives = FindObjectsByType<MissionObjectiveController>(FindObjectsSortMode.None);
            for (int i = objectiveMarkers.Count - 1; i >= 0; i--)
            {
                if (objectiveMarkers[i] != null)
                    Destroy(objectiveMarkers[i].gameObject);
            }
            objectiveMarkers.Clear();

            if (markerRoot == null || objectives == null) return;
            foreach (MissionObjectiveController objective in objectives)
            {
                if (objective == null) continue;
                GameObject marker = new GameObject("Objective_" + objective.ObjectiveName,
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                marker.transform.SetParent(markerRoot, false);
                RectTransform rect = marker.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(13f, 13f);
                Image image = marker.GetComponent<Image>();
                image.color = new Color(1f, 0.78f, 0.25f, 1f);
                image.raycastTarget = false;

                GameObject labelObject = new GameObject("Site_Label",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(marker.transform, false);
                RectTransform labelRect = labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
                labelRect.pivot = new Vector2(0.5f, 0.5f);
                labelRect.anchoredPosition = new Vector2(0f, 15f);
                labelRect.sizeDelta = new Vector2(38f, 18f);
                TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
                label.text = objective.ObjectiveName == "JAL" ? "JAL" :
                    objective.ObjectiveName == "ZAMEEN" ? "ZAM" : "JNG";
                label.font = TMP_Settings.defaultFontAsset;
                label.fontSize = 11f;
                label.color = Color.white;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                objectiveMarkers.Add(rect);
            }
        }

        private void UpdateObjectiveMarkers()
        {
            if (mapCamera == null || objectives == null || markerRoot == null) return;
            SquadAssignmentSystem localSquad = localPlayer != null
                ? localPlayer.GetComponent<SquadAssignmentSystem>() : null;
            int count = Mathf.Min(objectives.Length, objectiveMarkers.Count);
            for (int i = 0; i < count; i++)
            {
                MissionObjectiveController objective = objectives[i];
                RectTransform marker = objectiveMarkers[i];
                if (objective == null || marker == null || !objective.IsSpawned)
                {
                    if (marker != null) marker.gameObject.SetActive(false);
                    continue;
                }

                Vector3 viewport = mapCamera.WorldToViewportPoint(objective.transform.position);
                bool visible = viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f &&
                    viewport.y >= 0f && viewport.y <= 1f;
                marker.gameObject.SetActive(visible);
                if (!visible) continue;

                marker.anchoredPosition = new Vector2(
                    (viewport.x - 0.5f) * markerRoot.rect.width,
                    (viewport.y - 0.5f) * markerRoot.rect.height);

                byte owner = objective.ControllingSquad.Value;
                if (owner == MissionObjectiveController.NeutralSquad)
                    marker.GetComponent<Image>().color = new Color(1f, 0.78f, 0.25f, 1f);
                else if (localSquad != null && localSquad.SquadId.Value == owner)
                    marker.GetComponent<Image>().color = new Color(0.25f, 0.95f, 0.55f, 1f);
                else
                    marker.GetComponent<Image>().color = new Color(1f, 0.30f, 0.28f, 1f);
            }
        }

        private void OnDestroy()
        {
            if (mapImage != null && mapImage.texture == mapTexture) mapImage.texture = null;
            if (mapCamera != null) mapCamera.targetTexture = null;
            if (mapTexture != null)
            {
                mapTexture.Release();
                Destroy(mapTexture);
            }
        }
    }
}

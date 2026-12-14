#if UNITY_EDITOR
using System.Collections.Generic;
using Aaravali.Lite.Gameplay;
using Aaravali.Lite.Network;
using Aaravali.Lite.UI;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Editor
{
    /// <summary>
    /// Creates a deterministic playable greybox of the Aravalli region in the active scene.
    /// Generated objects are prototypes and can later be replaced by final art assets.
    /// </summary>
    public static class AaravaliWorldBuilder
    {
        private const string RootName = "AARAVALI_GENERATED_WORLD";
        private const string TerrainAssetPath = "Assets/Generated/AaravaliTerrainData.asset";
        private const int HeightResolution = 257;
        private const float WorldSize = 1200f;
        private const float WorldHeight = 190f;

        [MenuItem("Aaravali/Generate Aravalli Greybox World")]
        public static void GenerateWorld()
        {
            if (!EditorUtility.DisplayDialog("Generate Aravalli World",
                "This replaces the previously generated AARAVALI_GENERATED_WORLD root in the active scene. Continue?",
                "Generate", "Cancel")) return;

            GenerateWorldContents();
        }

        // Used by the one-click project setup and CI-driven Editor automation.
        public static void GenerateWorldForAutomation()
        {
            GenerateWorldContents();
        }

        private static void GenerateWorldContents()
        {
            GameObject oldRoot = GameObject.Find(RootName);
            if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot);

            EnsureFolder("Assets/Generated");
            TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
            if (terrainData == null)
            {
                terrainData = new TerrainData { heightmapResolution = HeightResolution };
                AssetDatabase.CreateAsset(terrainData, TerrainAssetPath);
            }
            terrainData.heightmapResolution = HeightResolution;
            terrainData.size = new Vector3(WorldSize, WorldHeight, WorldSize);
            terrainData.SetHeights(0, 0, BuildHeights());

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Generate Aravalli greybox");

            Terrain terrain = Terrain.CreateTerrainGameObject(terrainData).GetComponent<Terrain>();
            terrain.name = "Aravalli_Rugged_Terrain";
            terrain.transform.SetParent(root.transform, false);
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 5f;
            Material ground = CreateTerrainMaterial("Aaravali_Ground", new Color(0.36f, 0.31f, 0.22f));
            Material rock = CreateMaterial("Aaravali_Rock", new Color(0.29f, 0.27f, 0.23f));
            Material wall = CreateMaterial("Aaravali_Village_Walls", new Color(0.58f, 0.43f, 0.28f));
            Material roof = CreateMaterial("Aaravali_Roofs", new Color(0.24f, 0.18f, 0.13f));
            Material road = CreateMaterial("Aaravali_Dirt_Road", new Color(0.48f, 0.39f, 0.27f));
            terrain.materialTemplate = ground;

            CreateVillage(root.transform, wall, roof);
            CreateRockOutcrops(root.transform, rock);
            CreateRoads(root.transform, road);
            CreateNamedMapLandmarks(root.transform, wall, roof, rock);
            Transform[] spawnPoints = CreateSpawnPoints(root.transform);
            CreateNetworkGameplayObjects(root.transform, spawnPoints);
            CreateLootField(root.transform);
            CreateMissionObjectives(root.transform);
            CreateWildlifeAgents(root.transform);
            CreateNetworkVehicles(root.transform, roof, wall);
            CreateNetworkDoors(root.transform, wall, roof);

            if (Object.FindFirstObjectByType<Light>() == null)
            {
                GameObject sun = new GameObject("Aaravali_Sun");
                sun.transform.SetParent(root.transform);
                sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
                Light light = sun.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
            }

            EditorUtility.SetDirty(terrainData);
            AssetDatabase.SaveAssets();
            Scene active = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(active);
            Selection.activeGameObject = root;
            Debug.Log("Aaravali greybox generated: terrain, village blocks, rock outcrops, roads and 60 spawn markers. Replace prototype primitives with final art before release.");
        }

        private static void CreateNetworkDoors(Transform root, Material doorMaterial, Material trimMaterial)
        {
            Transform group = new GameObject("Network_Interactable_Doors").transform;
            group.SetParent(root, false);
            Vector3[] locations =
            {
                new Vector3(560f, 0f, 520f),
                new Vector3(545f, 0f, 545f),
                new Vector3(585f, 0f, 545f)
            };
            for (int i = 0; i < locations.Length; i++)
            {
                Vector3 p = locations[i];
                p.y = SampleApproxHeight(p.x, p.z) + 1.1f;
                GameObject door = new GameObject($"Village_Network_Door_{i + 1:00}");
                door.transform.SetParent(group, false);
                door.transform.position = p;
                door.transform.rotation = Quaternion.Euler(0f, i == 0 ? 0f : 90f, 0f);
                BoxCollider collider = Undo.AddComponent<BoxCollider>(door);
                collider.center = new Vector3(0.48f, 0f, 0f);
                collider.size = new Vector3(0.96f, 2.1f, 0.18f);
                Undo.AddComponent<NetworkObject>(door);
                Undo.AddComponent<NetworkTransform>(door);
                NetworkDoorInteractable interactable = Undo.AddComponent<NetworkDoorInteractable>(door);
                CreateVehiclePart(door.transform, "Door_Panel", new Vector3(0.48f, 0f, 0f),
                    new Vector3(0.96f, 2.1f, 0.16f), doorMaterial);
                CreateVehiclePart(door.transform, "Door_Handle", new Vector3(0.82f, 0f, 0.1f),
                    new Vector3(0.08f, 0.22f, 0.08f), trimMaterial);
                EditorUtility.SetDirty(interactable);
            }
        }

        private static void CreateNetworkVehicles(Transform root, Material bodyMaterial, Material trimMaterial)
        {
            Transform group = new GameObject("Network_Drivable_Vehicles").transform;
            group.SetParent(root, false);
            Vector3[] locations =
            {
                new Vector3(300f, 0f, 430f),
                new Vector3(760f, 0f, 420f),
                new Vector3(880f, 0f, 760f)
            };
            for (int i = 0; i < locations.Length; i++)
            {
                Vector3 location = locations[i];
                location.y = SampleApproxHeight(location.x, location.z) + 0.45f;
                GameObject vehicle = new GameObject($"Aravalli_Pickup_{i + 1:00}");
                vehicle.transform.SetParent(group, false);
                vehicle.transform.position = location;
                vehicle.transform.rotation = Quaternion.Euler(0f, i * 73f, 0f);
                Undo.RegisterCreatedObjectUndo(vehicle, "Create Aravalli network pickup");
                Rigidbody body = Undo.AddComponent<Rigidbody>(vehicle);
                body.mass = 1450f;
                body.drag = 0.12f;
                body.angularDrag = 2.5f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                BoxCollider collider = Undo.AddComponent<BoxCollider>(vehicle);
                collider.center = new Vector3(0f, 0.55f, 0f);
                collider.size = new Vector3(2.1f, 1.35f, 4.3f);
                Undo.AddComponent<NetworkObject>(vehicle);
                Undo.AddComponent<NetworkTransform>(vehicle);
                Undo.AddComponent<NetworkRigidbody>(vehicle);
                NetworkVehicleController controller = Undo.AddComponent<NetworkVehicleController>(vehicle);
                CreateVehiclePart(vehicle.transform, "Chassis", new Vector3(0f, 0.25f, 0f), new Vector3(2.0f, 0.55f, 4.1f), bodyMaterial);
                CreateVehiclePart(vehicle.transform, "Cabin", new Vector3(0f, 1.05f, 0.55f), new Vector3(1.8f, 0.95f, 1.85f), trimMaterial);
                CreateVehiclePart(vehicle.transform, "Cargo_Bed", new Vector3(0f, 0.72f, -1.25f), new Vector3(1.8f, 0.18f, 1.25f), trimMaterial);
                for (int wheel = 0; wheel < 4; wheel++)
                {
                    float x = wheel % 2 == 0 ? -1.05f : 1.05f;
                    float z = wheel < 2 ? 1.35f : -1.35f;
                    GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    tire.name = $"Wheel_{wheel + 1}";
                    tire.transform.SetParent(vehicle.transform, false);
                    tire.transform.localPosition = new Vector3(x, -0.1f, z);
                    tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    tire.transform.localScale = new Vector3(0.72f, 0.22f, 0.72f);
                    Collider tireCollider = tire.GetComponent<Collider>();
                    if (tireCollider != null) Object.DestroyImmediate(tireCollider);
                    tire.GetComponent<Renderer>().sharedMaterial = trimMaterial;
                }
                GameObject seat = new GameObject("Driver_Seat");
                seat.transform.SetParent(vehicle.transform, false);
                seat.transform.localPosition = new Vector3(0f, 1.05f, 0.35f);
                GameObject exit = new GameObject("Driver_Exit_Point");
                exit.transform.SetParent(vehicle.transform, false);
                exit.transform.localPosition = new Vector3(1.8f, 0.2f, 0f);
                var serialized = new SerializedObject(controller);
                serialized.FindProperty("driverSeat").objectReferenceValue = seat.transform;
                serialized.FindProperty("exitPoint").objectReferenceValue = exit.transform;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(vehicle);
            }
        }

        private static void CreateVehiclePart(Transform parent, string name, Vector3 localPosition,
            Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static float[,] BuildHeights()
        {
            var heights = new float[HeightResolution, HeightResolution];
            for (int z = 0; z < HeightResolution; z++)
            for (int x = 0; x < HeightResolution; x++)
            {
                float u = x / (float)(HeightResolution - 1);
                float v = z / (float)(HeightResolution - 1);
                float broad = Mathf.PerlinNoise(u * 3.2f + 13.7f, v * 3.2f + 4.1f);
                float detail = Mathf.PerlinNoise(u * 10.5f + 2.4f, v * 10.5f + 17.2f);
                float ridgeNoise = Mathf.PerlinNoise(u * 5.4f + 31.2f, v * 5.4f + 8.8f);
                float ridges = 1f - Mathf.Abs(ridgeNoise * 2f - 1f);
                float valley = Mathf.Clamp01(1f - Mathf.Abs(v - 0.52f) * 2.6f);
                float h = broad * 0.23f + detail * 0.035f + ridges * 0.10f;
                h += (1f - valley) * 0.06f;
                h = Mathf.Clamp01((h - 0.10f) * 1.32f);
                heights[z, x] = h;
            }
            return heights;
        }

        private static void CreateVillage(Transform root, Material wall, Material roof)
        {
            Transform village = new GameObject("Aravalli_Village_Greybox").transform;
            village.SetParent(root, false);
            Vector3 center = new Vector3(WorldSize * 0.52f, 0f, WorldSize * 0.48f);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 position = center + new Vector3(Mathf.Cos(angle) * 65f, 0f, Mathf.Sin(angle) * 48f);
                float groundY = SampleApproxHeight(position.x, position.z);
                position.y = groundY + 4f;
                GameObject house = GameObject.CreatePrimitive(PrimitiveType.Cube);
                house.name = $"Village_House_{i + 1:00}";
                house.transform.SetParent(village, false);
                house.transform.position = position;
                house.transform.rotation = Quaternion.Euler(0f, i * 29f, 0f);
                house.transform.localScale = new Vector3(12f + (i % 3) * 2f, 8f, 10f + (i % 2) * 2f);
                house.GetComponent<Renderer>().sharedMaterial = wall;

                GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cube);
                top.name = $"Village_Roof_{i + 1:00}";
                top.transform.SetParent(village, false);
                top.transform.position = position + Vector3.up * 4.8f;
                top.transform.rotation = house.transform.rotation;
                top.transform.localScale = new Vector3(13f + (i % 3) * 2f, 1.6f, 11f + (i % 2) * 2f);
                top.GetComponent<Renderer>().sharedMaterial = roof;
            }
        }

        private static void CreateRockOutcrops(Transform root, Material rock)
        {
            Transform group = new GameObject("Aravalli_Rock_Outcrops").transform;
            group.SetParent(root, false);
            for (int i = 0; i < 48; i++)
            {
                float x = Mathf.Repeat(i * 173.7f + 71f, WorldSize);
                float z = Mathf.Repeat(i * 293.1f + 119f, WorldSize);
                Vector3 p = new Vector3(x, SampleApproxHeight(x, z), z);
                GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = $"Rock_Outcrop_{i + 1:00}";
                boulder.transform.SetParent(group, false);
                boulder.transform.position = p + Vector3.up * 2.5f;
                boulder.transform.rotation = Quaternion.Euler(i * 13f, i * 37f, i * 19f);
                float scale = 5f + (i % 5) * 2.1f;
                boulder.transform.localScale = new Vector3(scale * 1.4f, scale, scale);
                boulder.GetComponent<Renderer>().sharedMaterial = rock;
            }
        }

        private static void CreateRoads(Transform root, Material road)
        {
            Transform group = new GameObject("Aravalli_Dirt_Roads").transform;
            group.SetParent(root, false);
            CreateRoadSegment(group, road, new Vector3(250f, 0f, 520f), new Vector3(720f, 0f, 560f), 10f, 0);
            CreateRoadSegment(group, road, new Vector3(620f, 0f, 180f), new Vector3(640f, 0f, 980f), 8f, 1);
            CreateRoadSegment(group, road, new Vector3(300f, 0f, 820f), new Vector3(940f, 0f, 350f), 7f, 2);
        }

        private static void CreateRoadSegment(Transform parent, Material material, Vector3 a, Vector3 b, float width, int index)
        {
            Vector3 mid = (a + b) * 0.5f;
            float y = SampleApproxHeight(mid.x, mid.z) + 0.35f;
            Vector3 delta = b - a;
            GameObject path = GameObject.CreatePrimitive(PrimitiveType.Cube);
            path.name = $"Dirt_Road_{index + 1}";
            path.transform.SetParent(parent, false);
            path.transform.position = new Vector3(mid.x, y, mid.z);
            path.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            path.transform.localScale = new Vector3(width, 0.45f, delta.magnitude);
            path.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateNamedMapLandmarks(Transform root, Material wall, Material roof, Material rock)
        {
            Transform waterRoot = new GameObject("Named_Lakes_And_Waterways").transform;
            waterRoot.SetParent(root, false);
            Material water = CreateMaterial("Aravalli_Lake_Water", new Color(0.12f, 0.39f, 0.48f, 0.82f));
            water.enableInstancing = true;
            CreateLake(waterRoot, water, "Jaisamand_Lake", new Vector3(220f, 0f, 250f), 190f, 125f);
            CreateLake(waterRoot, water, "Pichola_Lake", new Vector3(610f, 0f, 640f), 105f, 78f);
            CreateLake(waterRoot, water, "Fatehsagar_Lake", new Vector3(830f, 0f, 850f), 115f, 72f);
            CreateLake(waterRoot, water, "Udaisagar_Lake", new Vector3(960f, 0f, 270f), 150f, 95f);
            CreateLake(waterRoot, water, "Rajsamand_Lake", new Vector3(430f, 0f, 930f), 130f, 82f);

            Transform landmarkRoot = new GameObject("Mewar_Heritage_Landmarks").transform;
            landmarkRoot.SetParent(root, false);
            CreateFortSite(landmarkRoot, wall, roof, "Kumbhalgarh_Fort", new Vector3(180f, 0f, 930f), 1.0f);
            CreateFortSite(landmarkRoot, wall, roof, "Chittorgarh_Fort", new Vector3(1010f, 0f, 970f), 1.25f);
            CreatePalaceSite(landmarkRoot, wall, roof, "City_Palace", new Vector3(710f, 0f, 600f));
            CreateFortSite(landmarkRoot, wall, roof, "Sajjangarh_Monsoon_Palace", new Vector3(330f, 0f, 690f), 0.8f);
            CreateLocationMarker(landmarkRoot, "Jaisamand_Sanctuary", new Vector3(245f, 0f, 345f));
            CreateLocationMarker(landmarkRoot, "Nauchowki_Pal", new Vector3(475f, 0f, 900f));
            CreateLocationMarker(landmarkRoot, "Udaipur_City", new Vector3(675f, 0f, 665f));

            Transform forestRoot = new GameObject("Aravalli_Forest_Habitats").transform;
            forestRoot.SetParent(root, false);
            Material trunk = CreateMaterial("Aravalli_Tree_Trunk", new Color(0.25f, 0.16f, 0.09f));
            Material canopy = CreateMaterial("Aravalli_Tree_Canopy", new Color(0.16f, 0.31f, 0.17f));
            trunk.enableInstancing = true;
            canopy.enableInstancing = true;
            for (int i = 0; i < 54; i++)
            {
                float angle = i * 2.39996323f;
                float radius = 145f + (i % 9) * 18f;
                float x = Mathf.Repeat(420f + Mathf.Cos(angle) * radius, WorldSize);
                float z = Mathf.Repeat(350f + Mathf.Sin(angle) * radius, WorldSize);
                float groundY = SampleApproxHeight(x, z);
                float height = 5f + (i % 4) * 1.1f;
                CreateDecoration(PrimitiveType.Cylinder, forestRoot, $"Habitat_Tree_Trunk_{i:00}",
                    new Vector3(x, groundY + height * 0.35f, z), new Vector3(0.65f, height * 0.35f, 0.65f), trunk);
                CreateDecoration(PrimitiveType.Sphere, forestRoot, $"Habitat_Tree_Canopy_{i:00}",
                    new Vector3(x, groundY + height, z), new Vector3(3.2f, 3.6f, 3.2f), canopy);
            }

            CreateMapLabel(landmarkRoot, "JAL • JALASHEY", new Vector3(600f, 0f, 1060f));
            CreateMapLabel(landmarkRoot, "ZAMEEN • VIRASAT", new Vector3(600f, 0f, 120f));
            CreateMapLabel(landmarkRoot, "JUNGLE • ARAVALLI", new Vector3(120f, 0f, 580f));
        }


        private static void CreateLocationMarker(Transform parent, string markerName, Vector3 center)
        {
            Transform marker = new GameObject(markerName).transform;
            marker.SetParent(parent, false);
            float groundY = SampleApproxHeight(center.x, center.z);
            marker.position = new Vector3(center.x, groundY, center.z);
            CreateMapLabel(marker, markerName.Replace("_", " "), marker.position + Vector3.up * 4f);
        }

        private static void CreateLake(Transform parent, Material material, string lakeName, Vector3 center, float width, float depth)
        {
            float waterY = SampleApproxHeight(center.x, center.z) - 1.5f;
            GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lake.name = lakeName;
            lake.transform.SetParent(parent, false);
            lake.transform.position = new Vector3(center.x, waterY, center.z);
            lake.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f);
            lake.GetComponent<Renderer>().sharedMaterial = material;
            Collider lakeCollider = lake.GetComponent<Collider>();
            if (lakeCollider != null) Object.DestroyImmediate(lakeCollider);
            CreateMapLabel(parent, lakeName.Replace("_", " "), new Vector3(center.x, waterY + 2f, center.z));
        }

        private static void CreateFortSite(Transform parent, Material wall, Material roof, string siteName, Vector3 center, float scale)
        {
            Transform site = new GameObject(siteName).transform;
            site.SetParent(parent, false);
            float groundY = SampleApproxHeight(center.x, center.z);
            Vector3 basePosition = new Vector3(center.x, groundY, center.z);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 24f, 7f, Mathf.Sin(angle) * 24f) * scale;
                CreateDecoration(PrimitiveType.Cylinder, site, $"Fort_Tower_{i + 1}",
                    basePosition + offset, new Vector3(5f, 7f, 5f) * scale, wall);
                CreateDecoration(PrimitiveType.Cube, site, $"Fort_Wall_{i + 1}",
                    basePosition + new Vector3(Mathf.Cos(angle + Mathf.PI * 0.25f) * 18f, 4f, Mathf.Sin(angle + Mathf.PI * 0.25f) * 18f) * scale,
                    new Vector3(25f, 5f, 3f) * scale, roof);
            }
            CreateDecoration(PrimitiveType.Cube, site, "Fort_Central_Block",
                basePosition + Vector3.up * (8f * scale), new Vector3(22f, 16f, 22f) * scale, wall);
            CreateMapLabel(site, siteName.Replace("_", " "), basePosition + Vector3.up * 27f * scale);
        }

        private static void CreatePalaceSite(Transform parent, Material wall, Material roof, string siteName, Vector3 center)
        {
            Transform site = new GameObject(siteName).transform;
            site.SetParent(parent, false);
            float groundY = SampleApproxHeight(center.x, center.z);
            Vector3 basePosition = new Vector3(center.x, groundY, center.z);
            CreateDecoration(PrimitiveType.Cube, site, "Palace_Main_Block",
                basePosition + Vector3.up * 8f, new Vector3(34f, 16f, 24f), wall);
            CreateDecoration(PrimitiveType.Cube, site, "Palace_Courtyard_Wing",
                basePosition + new Vector3(28f, 5f, 0f), new Vector3(20f, 10f, 30f), wall);
            CreateDecoration(PrimitiveType.Cube, site, "Palace_Roof",
                basePosition + Vector3.up * 17f, new Vector3(38f, 2f, 28f), roof);
            CreateMapLabel(site, siteName.Replace("_", " "), basePosition + Vector3.up * 28f);
        }

        private static GameObject CreateDecoration(PrimitiveType type, Transform parent, string objectName,
            Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = objectName;
            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.transform.localScale = scale;
            Renderer renderer = item.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            Collider collider = item.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return item;
        }

        private static void CreateMapLabel(Transform parent, string label, Vector3 position)
        {
            GameObject labelObject = new GameObject($"Map_Label_{label.Replace(' ', '_')}");
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.position = position;
            TextMesh text = labelObject.AddComponent<TextMesh>();
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = 2.4f;
            text.fontSize = 48;
            text.color = Color.white;
            labelObject.transform.rotation = Quaternion.Euler(65f, 0f, 0f);
        }

        private static Transform[] CreateSpawnPoints(Transform root)
        {
            Transform group = new GameObject("BR_Spawn_Points_15_SQUADS").transform;
            group.SetParent(root, false);
            var points = new Transform[60];
            const float goldenAngle = 2.39996323f;

            for (int squad = 0; squad < 15; squad++)
            {
                float angle = squad * goldenAngle;
                float radius = 390f + (squad % 3) * 24f;
                float anchorX = WorldSize * 0.5f + Mathf.Cos(angle) * radius;
                float anchorZ = WorldSize * 0.5f + Mathf.Sin(angle) * radius;

                for (int member = 0; member < 4; member++)
                {
                    int index = squad * 4 + member;
                    float slotAngle = member * Mathf.PI * 0.5f + angle * 0.17f;
                    float x = anchorX + Mathf.Cos(slotAngle) * 9f;
                    float z = anchorZ + Mathf.Sin(slotAngle) * 9f;
                    GameObject marker = new GameObject($"Squad_{squad + 1:00}_Spawn_{member + 1}");
                    marker.transform.SetParent(group, false);
                    marker.transform.position = new Vector3(x, SampleApproxHeight(x, z), z);
                    marker.transform.rotation = Quaternion.LookRotation(
                        new Vector3(WorldSize * 0.5f - x, 0f, WorldSize * 0.5f - z));
                    points[index] = marker.transform;
                }
            }
            return points;
        }

        private static void CreateNetworkGameplayObjects(Transform root, Transform[] spawnPoints)
        {
            GameObject spawnObject = new GameObject("Aaravali_Network_Spawn_Manager");
            spawnObject.transform.SetParent(root, false);
            Undo.AddComponent<NetworkObject>(spawnObject);
            BattleRoyaleSpawnManager spawnManager = Undo.AddComponent<BattleRoyaleSpawnManager>(spawnObject);
            var spawnSerialized = new SerializedObject(spawnManager);
            SerializedProperty spawnArray = spawnSerialized.FindProperty("spawnPoints");
            spawnArray.arraySize = spawnPoints.Length;
            for (int i = 0; i < spawnPoints.Length; i++)
                spawnArray.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
            spawnSerialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject zoneObject = new GameObject("Aaravali_Network_Safe_Zone");
            zoneObject.transform.SetParent(root, false);
            zoneObject.transform.position = new Vector3(WorldSize * 0.5f, 0f, WorldSize * 0.5f);
            Undo.AddComponent<NetworkObject>(zoneObject);
            BattleRoyaleZoneController zone = Undo.AddComponent<BattleRoyaleZoneController>(zoneObject);
            LineRenderer zoneLine = Undo.AddComponent<LineRenderer>(zoneObject);
            zoneLine.useWorldSpace = true;
            zoneLine.loop = true;
            zoneLine.positionCount = 72;
            zoneLine.startWidth = 2f;
            zoneLine.endWidth = 2f;
            zoneLine.sharedMaterial = CreateMaterial("Safe_Zone_Boundary", new Color(0.95f, 0.22f, 0.16f));
            zoneLine.startColor = new Color(1f, 0.28f, 0.18f, 0.95f);
            zoneLine.endColor = zoneLine.startColor;
            Undo.AddComponent<BattleRoyaleZoneVisual>(zoneObject);
            var zoneSerialized = new SerializedObject(zone);
            zoneSerialized.FindProperty("initialRadius").floatValue = 520f;
            zoneSerialized.FindProperty("finalRadius").floatValue = 20f;
            zoneSerialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject matchObject = new GameObject("Aaravali_Network_Match_State");
            matchObject.transform.SetParent(root, false);
            Undo.AddComponent<NetworkObject>(matchObject);
            Undo.AddComponent<MatchStateManager>(matchObject);
        }

        private static void CreateMissionObjectives(Transform root)
        {
            Transform missionRoot = new GameObject("Jal_Zameen_Jungle_Mission_Objectives").transform;
            missionRoot.SetParent(root, false);
            Material jal = CreateMaterial("Mission_Jal_Marker", new Color(0.12f, 0.58f, 0.82f));
            Material zameen = CreateMaterial("Mission_Zameen_Marker", new Color(0.78f, 0.55f, 0.22f));
            Material jungle = CreateMaterial("Mission_Jungle_Marker", new Color(0.22f, 0.58f, 0.28f));
            Material wildlife = CreateMaterial("Mission_Wildlife_Marker", new Color(0.66f, 0.48f, 0.30f));
            CreateMissionObjective(missionRoot, "JAL • WATER PROTECT", "JAL", new Vector3(220f, 0f, 410f), jal);
            CreateMissionObjective(missionRoot, "ZAMEEN • HERITAGE", "ZAMEEN", new Vector3(710f, 0f, 600f), zameen);
            CreateMissionObjective(missionRoot, "JUNGLE • HABITAT", "JUNGLE", new Vector3(420f, 0f, 350f), jungle);
            CreateMissionObjective(missionRoot, "WILDLIFE • PROTECTION", "WILDLIFE", new Vector3(455f, 0f, 370f), wildlife);
        }

        private static void CreateMissionObjective(Transform parent, string objectName, string objectiveName,
            Vector3 position, Material markerMaterial)
        {
            position.y = SampleApproxHeight(position.x, position.z) + 0.8f;
            GameObject site = new GameObject("Mission_Objective_" + objectiveName);
            site.transform.SetParent(parent, false);
            site.transform.position = position;
            Undo.AddComponent<NetworkObject>(site);
            MissionObjectiveController controller = Undo.AddComponent<MissionObjectiveController>(site);
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("objectiveName").stringValue = objectiveName;
            serialized.FindProperty("captureRadius").floatValue = 28f;
            serialized.FindProperty("captureSeconds").floatValue = 18f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = objectName + "_Capture_Marker";
            marker.transform.SetParent(site.transform, false);
            marker.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            marker.transform.localScale = new Vector3(8f, 0.15f, 8f);
            marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
            Collider markerCollider = marker.GetComponent<Collider>();
            if (markerCollider != null) Object.DestroyImmediate(markerCollider);
            CreateMapLabel(site.transform, objectName, new Vector3(0f, 3f, 0f));
        }

        private static void CreateWildlifeAgents(Transform root)
        {
            Transform wildlifeRoot = new GameObject("Aravalli_Protected_Wildlife").transform;
            wildlifeRoot.SetParent(root, false);
            Material coat = CreateMaterial("Aravalli_Wildlife_Coat", new Color(0.48f, 0.31f, 0.18f));
            Material dark = CreateMaterial("Aravalli_Wildlife_Detail", new Color(0.19f, 0.13f, 0.09f));
            Vector3 habitat = new Vector3(420f, 0f, 350f);
            Vector3[] offsets =
            {
                new Vector3(-18f, 0f, -12f), new Vector3(16f, 0f, -8f),
                new Vector3(-9f, 0f, 19f), new Vector3(22f, 0f, 17f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 position = habitat + offsets[i];
                position.y = SampleApproxHeight(position.x, position.z) + 1f;
                GameObject animal = new GameObject($"Protected_Aravalli_Deer_{i + 1:00}");
                animal.transform.SetParent(wildlifeRoot, false);
                animal.transform.position = position;
                Undo.AddComponent<NetworkObject>(animal);
                Undo.AddComponent<NetworkTransform>(animal);
                WildlifeHabitatAgent agent = Undo.AddComponent<WildlifeHabitatAgent>(animal);
                var serialized = new SerializedObject(agent);
                serialized.FindProperty("habitatCenter").vector3Value = habitat;
                serialized.FindProperty("habitatRadius").floatValue = 85f;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                CreateWildlifePart(animal.transform, "Body", PrimitiveType.Capsule,
                    new Vector3(0f, 0.05f, 0f), new Vector3(0.65f, 1.15f, 0.65f),
                    Quaternion.Euler(90f, 0f, 0f), coat);
                CreateWildlifePart(animal.transform, "Head", PrimitiveType.Sphere,
                    new Vector3(0f, 0.48f, 0.86f), new Vector3(0.42f, 0.48f, 0.42f),
                    Quaternion.identity, coat);
                CreateWildlifePart(animal.transform, "Muzzle", PrimitiveType.Sphere,
                    new Vector3(0f, 0.30f, 1.12f), new Vector3(0.22f, 0.18f, 0.24f),
                    Quaternion.identity, dark);
                for (int leg = 0; leg < 4; leg++)
                {
                    float x = (leg % 2 == 0 ? -1f : 1f) * 0.22f;
                    float z = (leg < 2 ? -0.62f : 0.62f);
                    CreateWildlifePart(animal.transform, $"Leg_{leg + 1}", PrimitiveType.Capsule,
                        new Vector3(x, -0.48f, z), new Vector3(0.13f, 0.48f, 0.13f),
                        Quaternion.identity, dark);
                }
            }
        }

        private static void CreateWildlifePart(Transform parent, string partName, PrimitiveType primitive,
            Vector3 localPosition, Vector3 localScale, Quaternion localRotation, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.transform.localRotation = localRotation;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
        }

        private static void CreateLootField(Transform root)
        {
            Material ammoMaterial = CreateMaterial("Aaravali_Ammo_Loot", new Color(0.82f, 0.66f, 0.24f));
            Material armorMaterial = CreateMaterial("Aaravali_Armor_Loot", new Color(0.30f, 0.58f, 0.48f));
            Material healthMaterial = CreateMaterial("Aaravali_Health_Loot", new Color(0.72f, 0.22f, 0.20f));

            GameObject ammoPrefab = CreateLootPrefab("Aaravali_AmmoLoot", PrimitiveType.Cube,
                LootPickupType.Ammunition, 30, ammoMaterial);
            GameObject armorPrefab = CreateLootPrefab("Aaravali_ArmorLoot", PrimitiveType.Cube,
                LootPickupType.Armor, 50, armorMaterial);
            GameObject healthPrefab = CreateLootPrefab("Aaravali_HealthLoot", PrimitiveType.Sphere,
                LootPickupType.Health, 25, healthMaterial);

            // These pickups are placed in the scene as in-scene NetworkObjects, so they
            // are synchronized through NGO scene management rather than runtime prefab spawning.

            Transform lootRoot = new GameObject("BR_Loot_Field").transform;
            lootRoot.SetParent(root, false);
            for (int i = 0; i < 36; i++)
            {
                GameObject prefab = i % 3 == 0 ? armorPrefab : i % 3 == 1 ? healthPrefab : ammoPrefab;
                GameObject loot = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (loot == null) continue;
                loot.name = $"Loot_{i + 1:00}_{prefab.name}";
                loot.transform.SetParent(lootRoot, false);
                float angle = i * 2.39996323f;
                float radius = 70f + (i % 6) * 38f;
                float x = WorldSize * 0.52f + Mathf.Cos(angle) * radius;
                float z = WorldSize * 0.48f + Mathf.Sin(angle) * radius;
                loot.transform.position = new Vector3(x, SampleApproxHeight(x, z) + 0.65f, z);
                loot.transform.localScale = Vector3.one * 0.85f;
            }
        }

        private static GameObject CreateLootPrefab(string assetName, PrimitiveType primitive,
            LootPickupType type, int amount, Material material)
        {
            string path = $"Assets/Generated/{assetName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;

            GameObject temporary = GameObject.CreatePrimitive(primitive);
            temporary.name = assetName;
            Collider collider = temporary.GetComponent<Collider>();
            if (collider != null) collider.isTrigger = true;
            Renderer renderer = temporary.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            Undo.AddComponent<NetworkObject>(temporary);
            WorldLootPickup pickup = Undo.AddComponent<WorldLootPickup>(temporary);
            var serialized = new SerializedObject(pickup);
            serialized.FindProperty("pickupType").enumValueIndex = (int)type;
            serialized.FindProperty("amount").intValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            prefab = PrefabUtility.SaveAsPrefabAsset(temporary, path);
            Object.DestroyImmediate(temporary);
            return prefab;
        }

        public static void EnsureNetworkingBootstrap()
        {
            EnsureFolder("Assets/Generated");
            NetworkManager existingManager = Object.FindFirstObjectByType<NetworkManager>();
            GameObject networkRoot = existingManager != null
                ? existingManager.gameObject : GameObject.Find("Aaravali_Network_Root");
            if (networkRoot == null)
            {
                networkRoot = new GameObject("Aaravali_Network_Root");
                Undo.RegisterCreatedObjectUndo(networkRoot, "Create Aaravali network root");
            }

            NetworkManager manager = existingManager != null
                ? existingManager : networkRoot.GetComponent<NetworkManager>();
            if (manager == null) manager = Undo.AddComponent<NetworkManager>(networkRoot);
            UnityTransport transport = networkRoot.GetComponent<UnityTransport>();
            if (transport == null) transport = Undo.AddComponent<UnityTransport>(networkRoot);
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.EnableSceneManagement = true;

            string prefabPath = "Assets/Generated/AaravaliPlayer.prefab";
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (playerPrefab == null)
            {
                GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.name = "Aaravali_Player_Network_Prefab";
                player.transform.localScale = Vector3.one;
                Collider primitiveCollider = player.GetComponent<Collider>();
                if (primitiveCollider != null) Object.DestroyImmediate(primitiveCollider);
                CharacterController characterController = Undo.AddComponent<CharacterController>(player);
                characterController.height = 2f;
                characterController.radius = 0.45f;
                characterController.center = new Vector3(0f, 1f, 0f);
                characterController.stepOffset = 0.3f;
                characterController.slopeLimit = 45f;
                Undo.AddComponent<NetworkObject>(player);
                Undo.AddComponent<NetworkTransform>(player);
                Undo.AddComponent<PlayerStateSync>(player);
                Undo.AddComponent<SquadAssignmentSystem>(player);
                Undo.AddComponent<PlayerHealthArmorSystem>(player);
                Undo.AddComponent<PlayerCombatSystem>(player);
                Undo.AddComponent<NetworkPlayerMovement>(player);
                Undo.AddComponent<ThirdPersonCameraRig>(player);
                Undo.AddComponent<MobilePlayerMovementInput>(player);
                Undo.AddComponent<MobileCombatInput>(player);
                playerPrefab = PrefabUtility.SaveAsPrefabAsset(player, prefabPath);
                Object.DestroyImmediate(player);
            }
            // Repair an existing generated prefab as gameplay components evolve.
            // A stale prefab must not silently omit newly-required network/player scripts.
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                EnsurePrefabComponent<NetworkObject>(prefabContents);
                EnsurePrefabComponent<NetworkTransform>(prefabContents);
                EnsurePrefabComponent<CharacterController>(prefabContents);
                EnsurePrefabComponent<PlayerStateSync>(prefabContents);
                EnsurePrefabComponent<SquadAssignmentSystem>(prefabContents);
                EnsurePrefabComponent<PlayerHealthArmorSystem>(prefabContents);
                EnsurePrefabComponent<PlayerCombatSystem>(prefabContents);
                EnsurePrefabComponent<NetworkPlayerMovement>(prefabContents);
                EnsurePrefabComponent<ThirdPersonCameraRig>(prefabContents);
                EnsurePrefabComponent<MobilePlayerMovementInput>(prefabContents);
                EnsurePrefabComponent<MobileCombatInput>(prefabContents);

                CharacterController repairedController = prefabContents.GetComponent<CharacterController>();
                repairedController.height = 2f;
                repairedController.radius = 0.45f;
                repairedController.center = new Vector3(0f, 1f, 0f);
                repairedController.stepOffset = 0.3f;
                repairedController.slopeLimit = 45f;

                playerPrefab = PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
                if (playerPrefab == null)
                    throw new System.InvalidOperationException("Unity could not save the repaired Aaravali player prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }

            manager.NetworkConfig.PlayerPrefab = playerPrefab;

            if (Object.FindFirstObjectByType<UnityServicesBootstrap>() == null)
                Undo.AddComponent<UnityServicesBootstrap>(networkRoot);
            if (Object.FindFirstObjectByType<RoomRelayManager>() == null)
                Undo.AddComponent<RoomRelayManager>(networkRoot);
            if (Object.FindFirstObjectByType<DirectIpConnectionManager>() == null)
                Undo.AddComponent<DirectIpConnectionManager>(networkRoot);
            if (Object.FindFirstObjectByType<MatchmakerClient>() == null)
                Undo.AddComponent<MatchmakerClient>(networkRoot);
            if (Object.FindFirstObjectByType<DedicatedServerBootstrap>() == null)
                Undo.AddComponent<DedicatedServerBootstrap>(networkRoot);
            if (networkRoot.GetComponent<NetworkRootPersistence>() == null)
                Undo.AddComponent<NetworkRootPersistence>(networkRoot);
            if (networkRoot.GetComponent<MobilePerformanceBootstrap>() == null)
                Undo.AddComponent<MobilePerformanceBootstrap>(networkRoot);

            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(networkRoot);
        }

        private static T EnsurePrefabComponent<T>(GameObject prefabRoot) where T : Component
        {
            T component = prefabRoot.GetComponent<T>();
            return component != null ? component : prefabRoot.AddComponent<T>();
        }

        private static float SampleApproxHeight(float x, float z)
        {
            float u = Mathf.Clamp01(x / WorldSize);
            float v = Mathf.Clamp01(z / WorldSize);
            float broad = Mathf.PerlinNoise(u * 3.2f + 13.7f, v * 3.2f + 4.1f);
            float detail = Mathf.PerlinNoise(u * 10.5f + 2.4f, v * 10.5f + 17.2f);
            float ridgeNoise = Mathf.PerlinNoise(u * 5.4f + 31.2f, v * 5.4f + 8.8f);
            float ridges = 1f - Mathf.Abs(ridgeNoise * 2f - 1f);
            float valley = Mathf.Clamp01(1f - Mathf.Abs(v - 0.52f) * 2.6f);
            float h = broad * 0.23f + detail * 0.035f + ridges * 0.10f + (1f - valley) * 0.06f;
            return Mathf.Clamp01((h - 0.10f) * 1.32f) * WorldHeight;
        }

        private static Shader ResolveWorldShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
                throw new System.InvalidOperationException("No supported Unity shader was found. Verify the URP package and build settings.");
            return shader;
        }

        private static Material CreateTerrainMaterial(string name, Color color)
        {
            // Unity Terrain requires the dedicated URP Terrain/Lit shader.
            // A regular URP/Lit material can render magenta when assigned as Terrain.materialTemplate.
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader == null) terrainShader = Shader.Find("Nature/Terrain/Standard");
            if (terrainShader == null)
                throw new System.InvalidOperationException(
                    "No supported Terrain shader was found. Verify that the Universal Render Pipeline package is installed and active.");

            string path = $"Assets/Generated/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(terrainShader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != terrainShader)
            {
                material.shader = terrainShader;
            }

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateMaterial(string name, Color color)
        {
            string path = $"Assets/Generated/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = ResolveWorldShader();
            if (material != null)
            {
                if (material.shader == null || !material.shader.isSupported) material.shader = shader;
                material.color = color;
                EditorUtility.SetDirty(material);
                return material;
            }

            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif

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
            Material ground = CreateMaterial("Aaravali_Ground", new Color(0.36f, 0.31f, 0.22f));
            Material rock = CreateMaterial("Aaravali_Rock", new Color(0.29f, 0.27f, 0.23f));
            Material wall = CreateMaterial("Aaravali_Village_Walls", new Color(0.58f, 0.43f, 0.28f));
            Material roof = CreateMaterial("Aaravali_Roofs", new Color(0.24f, 0.18f, 0.13f));
            Material road = CreateMaterial("Aaravali_Dirt_Road", new Color(0.48f, 0.39f, 0.27f));
            terrain.materialTemplate = ground;

            CreateVillage(root.transform, wall, roof);
            CreateRockOutcrops(root.transform, rock);
            CreateRoads(root.transform, road);
            Transform[] spawnPoints = CreateSpawnPoints(root.transform);
            CreateNetworkGameplayObjects(root.transform, spawnPoints);
            CreateLootField(root.transform);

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

        private static Transform[] CreateSpawnPoints(Transform root)
        {
            Transform group = new GameObject("BR_Spawn_Points_60").transform;
            group.SetParent(root, false);
            var points = new Transform[60];
            for (int i = 0; i < 60; i++)
            {
                float angle = i * Mathf.PI * (3f - Mathf.Sqrt(5f));
                float radius = 390f + (i % 4) * 22f;
                float x = WorldSize * 0.5f + Mathf.Cos(angle) * radius;
                float z = WorldSize * 0.5f + Mathf.Sin(angle) * radius;
                GameObject marker = new GameObject($"Spawn_{i + 1:00}");
                marker.transform.SetParent(group, false);
                marker.transform.position = new Vector3(x, SampleApproxHeight(x, z), z);
                marker.transform.rotation = Quaternion.LookRotation(
                    new Vector3(WorldSize * 0.5f - x, 0f, WorldSize * 0.5f - z));
                points[i] = marker.transform;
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
            var zoneSerialized = new SerializedObject(zone);
            zoneSerialized.FindProperty("initialRadius").floatValue = 520f;
            zoneSerialized.FindProperty("finalRadius").floatValue = 20f;
            zoneSerialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject matchObject = new GameObject("Aaravali_Network_Match_State");
            matchObject.transform.SetParent(root, false);
            Undo.AddComponent<NetworkObject>(matchObject);
            Undo.AddComponent<MatchStateManager>(matchObject);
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
            manager.NetworkConfig.PlayerPrefab = playerPrefab;

            if (Object.FindFirstObjectByType<UnityServicesBootstrap>() == null)
                Undo.AddComponent<UnityServicesBootstrap>(networkRoot);
            if (Object.FindFirstObjectByType<RoomRelayManager>() == null)
                Undo.AddComponent<RoomRelayManager>(networkRoot);
            if (Object.FindFirstObjectByType<MatchmakerClient>() == null)
                Undo.AddComponent<MatchmakerClient>(networkRoot);
            if (Object.FindFirstObjectByType<DedicatedServerBootstrap>() == null)
                Undo.AddComponent<DedicatedServerBootstrap>(networkRoot);
            if (networkRoot.GetComponent<NetworkRootPersistence>() == null)
                Undo.AddComponent<NetworkRootPersistence>(networkRoot);

            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(networkRoot);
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

        private static Material CreateMaterial(string name, Color color)
        {
            string path = $"Assets/Generated/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                material.color = color;
                EditorUtility.SetDirty(material);
                return material;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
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

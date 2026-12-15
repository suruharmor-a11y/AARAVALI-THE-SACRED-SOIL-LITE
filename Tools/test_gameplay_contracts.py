#!/usr/bin/env python3
"""Static contract tests for core Battle Royale gameplay authority and flow."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]


def source(path: str) -> str:
    return (ROOT / path).read_text(encoding="utf-8")


class GameplayContractTests(unittest.TestCase):
    def test_squad_assignment_supports_fifteen_four_player_squads(self):
        code = source("Assets/Scripts/Network/SquadAssignmentSystem.cs")
        self.assertIn("SquadCount = 15", code)
        self.assertIn("PlayersPerSquad = 4", code)
        self.assertIn("MaximumPlayers = SquadCount * PlayersPerSquad", code)
        self.assertIn("NetworkVariable<byte> SquadId", code)
        self.assertIn("counts[i] < teamSize", code)

    def test_squad_assignment_updates_server_owned_team_id(self):
        code = source("Assets/Scripts/Network/SquadAssignmentSystem.cs")
        self.assertIn("assignment.SquadId.Value = (byte)squad", code)
        self.assertIn("playerState.SetTeam(squad + 1)", code)
        state = source("Assets/Scripts/Network/PlayerStateSync.cs")
        self.assertIn("if (IsServer) TeamId.Value", state)

    def test_squad_assignment_rejects_players_over_sixty(self):
        code = source("Assets/Scripts/Network/SquadAssignmentSystem.cs")
        self.assertIn("MaximumPlayers = SquadCount * PlayersPerSquad", code)
        self.assertIn("rejectedClients.Add(client.ClientId)", code)
        self.assertIn("manager.DisconnectClient(rejectedClient)", code)
        self.assertIn("ARAVALI match is full", code)

    def test_squad_friendly_fire_is_blocked(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("SquadAssignmentSystem shooterSquad", code)
        self.assertIn("ServerAntiCheatPolicy.CanDamageSquad", code)
        self.assertIn("Prevent friendly fire", code)

    def test_three_weapon_loadout_switches_server_side_and_keeps_ammo_per_weapon(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn('displayName = "Assault Rifle"', code)
        self.assertIn('displayName = "SMG"', code)
        self.assertIn('displayName = "Sniper Rifle"', code)
        self.assertIn('displayName = "Aravalli Dhanush"', code)
        self.assertIn("SwitchWeaponRequestRpc", code)
        self.assertIn("magazineAmmoByWeapon", code)
        self.assertIn("reserveAmmoByWeapon", code)

    def test_weapon_fire_is_disabled_outside_live_match(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("match.Phase.Value != MatchPhase.InProgress", code)
        self.assertIn("MatchStateManager match = FindFirstObjectByType<MatchStateManager>()", code)

    def test_combat_requests_are_server_rpc_and_owner_only(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn('[Rpc(SendTo.Server)]', code)
        self.assertGreaterEqual(code.count('rpcParams.Receive.SenderClientId != OwnerClientId'), 4)
        self.assertIn("target.ApplyDamageServer", code)
        self.assertIn("MagazineAmmo.Value--", code)
        self.assertIn("maximumRange", code)
        self.assertIn("float.IsNaN(requestedDirection.x)", code)
        self.assertIn("nextWeaponSwitchTime", code)

    def test_services_bootstrap_serializes_initialization_and_allows_retry(self):
        code = source("Assets/Scripts/Network/UnityServicesBootstrap.cs")
        self.assertIn("private Task initializationTask", code)
        self.assertIn("if (initializationTask != null) return initializationTask", code)
        self.assertIn("RetryInitializationAsync", code)
        self.assertIn("Application.cloudProjectId", code)
        self.assertIn("Project Settings > Services", code)

    def test_spawn_manager_waits_for_network_player_object_and_deduplicates_placement(self):
        code = source("Assets/Scripts/Gameplay/BattleRoyaleSpawnManager.cs")
        self.assertIn("OnClientConnectedCallback", code)
        self.assertIn("PlaceWhenPlayerExists", code)
        self.assertIn("pendingClients", code)
        self.assertIn("!pendingClients.Add(clientId)", code)
        self.assertIn("assignedClients.Add(clientId)", code)
        self.assertIn("pendingClients.Remove(clientId)", code)
        self.assertIn("player.transform.SetPositionAndRotation", code)
        self.assertIn("spawn point {index} is unassigned", code)
        self.assertIn("towardCenter.sqrMagnitude > 0.001f", code)
        self.assertIn("Mathf.Clamp(fallbackRadius, 0f, 500f)", code)

    def test_match_starts_only_with_spawned_alive_players_and_handles_empty_finish(self):
        code = source("Assets/Scripts/Gameplay/MatchStateManager.cs")
        self.assertIn("int readyPlayers = CountAlivePlayers(manager)", code)
        self.assertIn("if (readyPlayers >= minimumPlayers)", code)
        self.assertIn("if (readyPlayers < minimumPlayers)", code)
        self.assertIn("MatchPhase.Warmup", code)
        self.assertIn("WarmupCountdown.Value = warmupSeconds", code)
        self.assertIn("CountAliveTeams(manager)", code)
        self.assertIn("WinnerSquadId.Value", code)
        self.assertIn("? FindLastSurvivor(manager) : ulong.MaxValue", code)
        self.assertIn("lobby.SetMatchStartedAsync(false)", code)

    def test_safe_zone_clears_fractional_damage_for_eliminated_players(self):
        code = source("Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs")
        self.assertIn("health.IsEliminated.Value", code)
        self.assertIn("fractionalDamage.Remove(client.ClientId)", code)
        self.assertIn("if (damage > 0) health.ApplyDamageServer(damage)", code)

    def test_safe_zone_preserves_fractional_damage(self):
        code = source("Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs")
        self.assertIn("Dictionary<ulong, float> fractionalDamage", code)
        self.assertIn("damagePerSecond * tickSeconds", code)
        self.assertIn("Mathf.FloorToInt(carry)", code)
        self.assertIn("health.ApplyDamageServer(damage)", code)

    def test_safe_zone_waits_for_live_match_and_resets_at_match_start(self):
        code = source("Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs")
        self.assertIn("matchState.Phase.Value != MatchPhase.InProgress", code)
        self.assertIn("if (!matchHasStarted)", code)
        self.assertIn("elapsed = 0f", code)
        self.assertIn("Radius.Value = initialRadius", code)
        self.assertIn("fractionalDamage.Clear()", code)

    def test_safe_zone_visual_uses_replicated_circle_and_world_builder_wires_it(self):
        code = source("Assets/Scripts/Gameplay/BattleRoyaleZoneVisual.cs")
        self.assertIn("zone.Center.Value", code)
        self.assertIn("zone.Radius.Value", code)
        self.assertIn("line.SetPosition(i", code)
        builder = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("Undo.AddComponent<BattleRoyaleZoneVisual>(zoneObject)", builder)
        self.assertIn("zoneLine.positionCount = 72", builder)

    def test_safe_zone_center_drifts_and_replicates_to_clients(self):
        code = source("Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs")
        self.assertIn("NetworkVariable<Vector3> Center", code)
        self.assertIn("maximumCenterShift", code)
        self.assertIn("targetCenter = initialCenter", code)
        self.assertIn("Center.Value = Vector3.Lerp(initialCenter, targetCenter, t)", code)
        self.assertIn("Vector3 center = Center.Value", code)

    def test_loot_pickups_are_server_validated_and_distance_checked(self):
        code = source("Assets/Scripts/Gameplay/WorldLootPickup.cs")
        self.assertIn("[Rpc(SendTo.Server)]", code)
        self.assertIn("rpcParams.Receive.SenderClientId", code)
        self.assertIn("ServerAntiCheatPolicy.IsPickupInRange", code)
        self.assertIn("playerHealth.IsEliminated.Value", code)
        self.assertIn("ServerLineOfSight.HasClearPath", code)
        self.assertIn("NetworkObject.Despawn(true)", code)

    def test_hud_reads_replicated_match_and_player_state(self):
        code = source("Assets/Scripts/UI/BattleRoyaleHUD.cs")
        self.assertIn("MatchStateManager", code)
        self.assertIn("AlivePlayers.Value", code)
        self.assertIn("CurrentWeaponName", code)
        self.assertIn("MagazineAmmo.Value", code)
        self.assertIn("PlayerStateSync", code)

    def test_battle_hud_displays_safe_zone_radius(self):
        code = source("Assets/Scripts/UI/BattleRoyaleHUD.cs")
        self.assertIn("BattleRoyaleZoneController safeZone", code)
        self.assertIn("safeZone.Radius.Value", code)
        self.assertIn("SAFE ZONE:", code)

    def test_editor_validator_checks_scene_networkobject_requirements(self):
        code = source("Assets/Editor/AaravaliProjectValidator.cs")
        self.assertIn("requires a NetworkObject", code)
        self.assertIn("NetworkConfig.PlayerPrefab", code)
        self.assertIn("MatchmakerClient", code)
        self.assertIn("NetworkPlayerMovement", code)

    def test_build_automation_has_android_and_dedicated_server_targets(self):
        code = source("Assets/Editor/AaravaliBuildAutomation.cs")
        self.assertIn("Build Android Development APK", code)
        self.assertIn("Build Linux Dedicated Server", code)
        self.assertIn("AndroidArchitecture.ARM64", code)
        self.assertIn("StandaloneBuildSubtarget.Server", code)
        self.assertIn("BuildPipeline.BuildPlayer", code)
        self.assertIn("DEVELOPMENT APK", code)

    def test_hud_rebinds_components_when_network_player_respawns(self):
        code = source("Assets/Scripts/UI/BattleRoyaleHUD.cs")
        self.assertIn("boundPlayerNetworkObjectId != local.NetworkObjectId", code)
        self.assertIn("boundPlayerNetworkObjectId = local.NetworkObjectId", code)

    def test_hud_shows_local_squad_and_elimination_placement(self):
        hud = source("Assets/Scripts/UI/BattleRoyaleHUD.cs")
        builder = source("Assets/Editor/AaravaliGameplayUIBuilder.cs")
        self.assertIn("squadAssignment.SquadId.Value + 1", hud)
        self.assertIn("playerState.Placement.Value", hud)
        self.assertIn('FindProperty("squadLabel")', builder)
        self.assertIn('FindProperty("placementLabel")', builder)

    def test_dedicated_match_start_uses_validated_allocation_roster_size(self):
        match = source("Assets/Scripts/Gameplay/MatchStateManager.cs")
        server = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        self.assertIn("ConfigureMinimumPlayersForServer(int expectedPlayers)", match)
        self.assertIn("Mathf.Clamp(expectedPlayers, 2, SquadAssignmentSystem.MaximumPlayers)", match)
        self.assertIn("matchState.ConfigureMinimumPlayersForServer(expectedPlayerIds.Count)", server)
        self.assertIn("await LoadExpectedMatchPlayersAsync(config.AllocationId)", server)
        self.assertLess(server.index("await LoadExpectedMatchPlayersAsync(config.AllocationId)"),
                        server.index("matchState.ConfigureMinimumPlayersForServer(expectedPlayerIds.Count)"))
        self.assertLess(server.index("matchState.ConfigureMinimumPlayersForServer(expectedPlayerIds.Count)"),
                        server.index("networkManager.StartServer()"))

    def test_match_and_safe_zone_configuration_is_bounded_server_side(self):
        match = source("Assets/Scripts/Gameplay/MatchStateManager.cs")
        zone = source("Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs")
        self.assertIn("Mathf.Clamp(minimumPlayers, 2, SquadAssignmentSystem.MaximumPlayers)", match)
        self.assertIn("Dedicated servers override this from the validated Matchmaker allocation roster", match)
        self.assertIn("minimumPlayers = Mathf.Clamp(minimumPlayers, 2, SquadAssignmentSystem.MaximumPlayers)", match)
        self.assertIn("Mathf.Clamp(countdownSeconds, 3, 120)", match)
        self.assertIn("Mathf.Clamp(initialRadius, 20f, 1000f)", zone)
        self.assertIn("Mathf.Clamp(finalRadius, 1f, initialRadius)", zone)
        self.assertIn("Mathf.Clamp(shrinkDuration, 30f, 3600f)", zone)
        self.assertIn("Mathf.Clamp(damagePerSecond, 0f, 100f)", zone)

    def test_tactical_minimap_tracks_local_player_and_replicated_objectives(self):
        code = source("Assets/Scripts/UI/BattleRoyaleMinimap.cs")
        self.assertIn("NetworkManager.Singleton.LocalClient.PlayerObject", code)
        self.assertIn("WorldToViewportPoint", code)
        self.assertIn("MissionObjectiveController", code)
        self.assertIn("ControllingSquad.Value", code)
        self.assertIn('? "JAL" :', code)
        self.assertIn('? "ZAM" : "JNG"', code)
        self.assertIn("mapCamera.orthographic = true", code)
        self.assertIn("mapCamera.enabled = false", code)
        self.assertIn("mapCamera.Render()", code)
        self.assertIn("RenderTexture", code)
        builder = source("Assets/Editor/AaravaliGameplayUIBuilder.cs")
        self.assertIn("BattleRoyale_Minimap_Frame", builder)
        self.assertIn('AddComponent<BattleRoyaleMinimap>()', builder)
        validator = source("Assets/Editor/AaravaliProjectValidator.cs")
        self.assertIn("BattleRoyaleMinimap", validator)

    def test_gameplay_ui_builder_wires_hud_and_touch_buttons(self):
        code = source("Assets/Editor/AaravaliGameplayUIBuilder.cs")
        self.assertIn("Build Mobile Gameplay HUD", code)
        self.assertIn("BattleRoyaleHUD", code)
        self.assertIn("MobileVirtualJoystick", code)
        self.assertIn("Weapon_Switch_Button", code)
        self.assertIn("MobileTouchLookArea", code)
        self.assertIn("UnityEventTools.AddPersistentListener", code)

    def test_mobile_jump_router_targets_local_player(self):
        code = source("Assets/Scripts/UI/MobileJumpInputRouter.cs")
        self.assertIn("LocalClient.PlayerObject", code)
        self.assertIn("input.JumpPressed()", code)

    def test_online_menu_builder_wires_lobby_controls_and_persistent_network_root(self):
        code = source("Assets/Editor/AaravaliMenuBuilder.cs")
        self.assertIn("Build Online Main Menu", code)
        self.assertIn("EnsureNetworkingBootstrap()", code)
        self.assertIn("OnlineLobbyUI", code)
        self.assertIn("Join_Code_Button", code)
        self.assertIn("InputSystemUIInputModule", code)

    def test_host_loads_gameplay_scene_and_network_root_persists(self):
        relay = source("Assets/Scripts/Network/RoomRelayManager.cs")
        persistence = source("Assets/Scripts/Network/NetworkRootPersistence.cs")
        self.assertIn('LoadScene(', relay)
        self.assertIn('lobbyScene, LoadSceneMode.Single', relay)
        self.assertIn('const string lobbyScene = "02_Lobby"', relay)
        self.assertIn('03_BattleRoyale_Aravalli', relay)
        self.assertIn('StartBattleFromLobbyAsync', relay)
        self.assertIn("DontDestroyOnLoad(gameObject)", persistence)

    def test_procedural_world_builder_creates_map_and_spawn_markers(self):
        code = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("TerrainData", code)
        self.assertIn("BuildHeights()", code)
        self.assertIn("CreateVillage", code)
        self.assertIn("CreateRockOutcrops", code)
        self.assertIn("CreateLootField", code)
        self.assertIn("CreateLootPrefab", code)
        self.assertIn("new Transform[60]", code)
        self.assertIn("squad < 15", code)
        self.assertIn("member < 4", code)
        self.assertIn("Generate Aravalli Greybox World", code)

    def test_generated_player_prefab_is_repaired_when_existing_asset_is_stale(self):
        builder = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("PrefabUtility.LoadPrefabContents(prefabPath)", builder)
        self.assertIn("EnsurePrefabComponent<MobileCombatInput>(prefabContents)", builder)
        self.assertIn("EnsurePrefabComponent<NetworkTransform>(prefabContents)", builder)
        self.assertIn("PrefabUtility.UnloadPrefabContents(prefabContents)", builder)
        self.assertIn("Unity could not save the repaired Aaravali player prefab", builder)

    def test_four_squad_members_share_one_spawn_cluster(self):
        builder = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("for (int squad = 0; squad < 15; squad++)", builder)
        self.assertIn("int index = squad * 4 + member", builder)
        manager = source("Assets/Scripts/Gameplay/BattleRoyaleSpawnManager.cs")
        self.assertIn("squad.SquadId.Value * teamSize", manager)
        self.assertIn("squad.SquadMemberIndex.Value", manager)

    def test_server_authoritative_movement_clamps_owner_input(self):
        code = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        self.assertRegex(code, r"\[Rpc\(SendTo\.Server(?:,\s*RequireOwnership\s*=\s*(?:true|false))?\)\]")
        self.assertIn("rpcParams.Receive.SenderClientId != OwnerClientId", code)
        self.assertIn("Vector2.ClampMagnitude(move, 1f)", code)
        self.assertIn("float.IsNaN(yaw)", code)
        self.assertIn("controller.Move", code)
        self.assertIn("if (!IsServer", code)

    def test_third_person_camera_is_owner_local_and_uses_collision_avoidance(self):
        code = source("Assets/Scripts/Gameplay/ThirdPersonCameraRig.cs")
        self.assertIn("if (!IsOwner)", code)
        self.assertIn("Physics.SphereCast", code)
        self.assertIn("CurrentYaw", code)
        self.assertIn("AddLookInput", code)

    def test_camera_collision_query_saturation_fails_closed(self):
        code = source("Assets/Scripts/Gameplay/ThirdPersonCameraRig.cs")
        self.assertIn("hitCount >= cameraHits.Length", code)
        self.assertIn("nearestDistance = 0.5f", code)
        self.assertIn("Physics.SphereCastNonAlloc", code)

    def test_mobile_movement_sends_throttled_input_and_jump(self):
        code = source("Assets/Scripts/UI/MobilePlayerMovementInput.cs")
        self.assertIn("sendInterval", code)
        self.assertIn("movement.SubmitInput(moveInput, cameraYaw, jumpQueued)", code)
        self.assertIn("JumpPressed", code)

    def test_virtual_joystick_drives_owner_movement_input(self):
        code = source("Assets/Scripts/UI/MobileVirtualJoystick.cs")
        self.assertIn("IPointerDownHandler", code)
        self.assertIn("IDragHandler", code)
        self.assertIn("movementInput.SetMoveInput(Value)", code)
        self.assertIn("input.ClearMoveInput()", code)

    def test_touch_look_drives_third_person_camera_input(self):
        code = source("Assets/Scripts/UI/MobileTouchLookArea.cs")
        self.assertIn("IPointerDownHandler", code)
        self.assertIn("IDragHandler", code)
        self.assertIn("movementInput.SetLookInput(delta)", code)

    def test_mobile_combat_input_checks_local_ownership(self):
        code = source("Assets/Scripts/UI/MobileCombatInput.cs")
        self.assertIn("playerNetworkObject.IsOwner", code)
        self.assertIn("combat.RequestFire", code)
        self.assertIn("combat.RequestReload", code)
        self.assertIn("combat.RequestNextWeapon", code)

    def test_mobile_loot_input_requests_server_validated_pickup(self):
        code = source("Assets/Scripts/UI/MobileLootPickupInput.cs")
        self.assertIn("Physics.Raycast", code)
        self.assertIn("pickup.RequestPickup()", code)

    def test_jal_zameen_jungle_objectives_are_server_authoritative(self):
        code = source("Assets/Scripts/Gameplay/MissionObjectiveController.cs")
        self.assertIn("Physics.OverlapSphereNonAlloc", code)
        self.assertIn("NetworkVariable<byte> ControllingSquad", code)
        self.assertIn("NetworkVariable<float> CaptureProgress", code)
        self.assertIn("health.IsEliminated.Value", code)
        self.assertIn("ObjectivePoints.Value = Mathf.Clamp(ObjectivePoints.Value + 5, 0, 1000000)", code)
        self.assertIn("ObjectivePoints.Value = Mathf.Clamp(ObjectivePoints.Value + 1, 0, 1000000)", code)
        builder = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("CreateMissionObjectives(root.transform)", builder)
        self.assertIn('"JAL", new Vector3(220f, 0f, 410f)', builder)
        self.assertIn('"ZAMEEN", new Vector3(710f, 0f, 600f)', builder)
        self.assertIn('"JUNGLE", new Vector3(420f, 0f, 350f)', builder)

    def test_editor_validator_checks_mission_sites_and_networked_wildlife(self):
        code = source("Assets/Editor/AaravaliProjectValidator.cs")
        self.assertIn("MissionObjectiveController[] objectives", code)
        self.assertIn("WildlifeHabitatAgent[] wildlife", code)
        self.assertIn("requires NetworkTransform", code)

    def test_wildlife_player_scans_are_throttled_for_mobile_server_performance(self):
        code = source("Assets/Scripts/Gameplay/WildlifeHabitatAgent.cs")
        self.assertIn("PlayerScanInterval = 0.25f", code)
        self.assertIn("Time.time >= nextPlayerScanTime", code)
        self.assertIn("cachedNearestPlayer = FindNearestPlayer(out playerScanSaturated)", code)
        self.assertIn("Transform nearestPlayer = cachedNearestPlayer", code)

    def test_wildlife_does_not_wander_on_incomplete_player_scan(self):
        code = source("Assets/Scripts/Gameplay/WildlifeHabitatAgent.cs")
        self.assertIn("FindNearestPlayer(out playerScanSaturated)", code)
        self.assertIn("saturated = count >= nearby.Length", code)
        self.assertIn("if (playerScanSaturated && cachedNearestPlayer == null) return", code)

    def test_protected_wildlife_wanders_and_flees_nearby_players(self):
        code = source("Assets/Scripts/Gameplay/WildlifeHabitatAgent.cs")
        self.assertIn("if (!IsServer || !IsSpawned) return", code)
        self.assertIn("FindNearestPlayer(out bool saturated)", code)
        self.assertIn("fleeSpeed", code)
        self.assertIn("Terrain.activeTerrain", code)
        builder = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("CreateWildlifeAgents(root.transform)", builder)
        self.assertIn("Protected_Aravalli_Deer_", builder)
        self.assertIn("Undo.AddComponent<NetworkTransform>(animal)", builder)

    def test_match_assigns_elimination_by_client_identity(self):
        code = source("Assets/Scripts/Gameplay/MatchStateManager.cs")
        self.assertIn("Dictionary<ulong, Action> eliminationHandlers", code)
        self.assertIn("Action handler = () => HandlePlayerEliminated(clientId)", code)
        self.assertIn("state.SetPlacement(alive + 1)", code)
        self.assertIn("winnerState.SetPlacement(1)", code)

    def test_elimination_updates_alive_state(self):
        code = source("Assets/Scripts/Gameplay/PlayerHealthArmorSystem.cs")
        self.assertIn("IsEliminated.Value = true", code)
        self.assertIn("state.SetAlive(false)", code)

    def test_relay_supports_join_by_lobby_code(self):
        code = source("Assets/Scripts/Network/RoomRelayManager.cs")
        self.assertIn("JoinByCodeAsync(string lobbyCode)", code)
        self.assertIn("JoinLobbyByCodeAsync(lobbyCode.Trim())", code)
        self.assertIn("CurrentLobbyCode", code)

    def test_online_lobby_ui_exposes_create_quick_join_invite_and_leave(self):
        code = source("Assets/Scripts/UI/OnlineLobbyUI.cs")
        self.assertIn("CreateRoomClicked", code)
        self.assertIn("QuickJoinClicked", code)
        self.assertIn("JoinCodeClicked", code)
        self.assertIn("LeaveRoomClicked", code)
        self.assertIn("relay.CurrentLobbyCode", code)

    def test_relay_client_cleans_up_after_host_disconnect(self):
        code = source("Assets/Scripts/Network/RoomRelayManager.cs")
        self.assertIn("HandleNetworkDisconnect", code)
        self.assertIn("clientId != manager.LocalClientId", code)
        self.assertIn('StatusChanged?.Invoke("Host disconnected. Leaving the room...")', code)

    def test_rocket_science_cloud_code_allocator_exposes_allocate_and_poll(self):
        code = source("CloudCode/RocketScienceAllocator/Project/RocketScienceAllocator.cs")
        self.assertIn('CloudCodeFunction("Matchmaker_AllocateServer")', code)
        self.assertIn('CloudCodeFunction("Matchmaker_PollAllocation")', code)
        self.assertIn("ROCKET_SCIENCE_MULTIPLAY_API_KEY", code)
        self.assertIn("AssignmentData.IpPort", code)
        self.assertIn("ROCKET_SCIENCE_MULTIPLAY_FLEET_ID", code)
        self.assertIn("ROCKET_SCIENCE_MULTIPLAY_BUILD_CONFIG_ID", code)
        self.assertIn("ROCKET_SCIENCE_MULTIPLAY_REGION_ID", code)
        self.assertNotIn("SET_FLEET_ID", code)
        self.assertNotIn("SET_DEFAULT_REGION_ID", code)
        self.assertIn("did not contain a valid MatchId", code)
        self.assertIn("success without an allocationId", code)
        self.assertIn("request.AllocationData.TryGetValue", code)

    def test_dedicated_server_uses_rocket_science_hosting_sdk(self):
        code = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        self.assertIn("using RocketScience.Services.Multiplay", code)
        self.assertNotIn("using Unity.Services.Multiplay", code)

    def test_matchmaker_client_requests_60_player_queue_and_connects_to_assignment(self):
        code = source("Assets/Scripts/Network/MatchmakerClient.cs")
        self.assertIn('QueueName = "AARAVALI_BR_60"', code)
        self.assertIn("CreateTicketAsync", code)
        self.assertIn("GetTicketAsync", code)
        self.assertIn("MultiplayAssignment.StatusOptions.Found", code)
        self.assertIn("transport.SetConnectionData(assignment.Ip", code)
        self.assertIn("manager.StartClient()", code)
        self.assertIn("TimeSpan.FromSeconds(25)", code)
        self.assertIn("Task.WhenAny", code)
        self.assertIn("DeleteTicketAsync", code)
        self.assertIn("MaximumSearchDuration = TimeSpan.FromMinutes(2)", code)
        self.assertIn("searchTimer.Elapsed >= MaximumSearchDuration", code)

    def test_main_menu_exposes_matchmaking_and_cancel_buttons(self):
        menu = source("Assets/Editor/AaravaliMenuBuilder.cs")
        ui = source("Assets/Scripts/UI/OnlineLobbyUI.cs")
        self.assertIn("FIND DEDICATED MATCH", menu)
        self.assertIn("CANCEL SEARCH", menu)
        self.assertIn("matchmakeButton", ui)
        self.assertIn("CancelMatchmakingAsync", ui)

    def test_dedicated_server_bootstrap_targets_60_and_uses_multiplay_allocation(self):
        code = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        self.assertIn("MaximumPlayers = 60", code)
        self.assertIn("SubscribeToServerEventsAsync", code)
        self.assertIn("StartServerQueryHandlerAsync", code)
        self.assertIn("StartServer()", code)
        self.assertIn("ReadyServerForPlayersAsync", code)
        self.assertIn("world reset and process returned to ready pool", code)
        self.assertIn("ReloadGameplaySceneAsync", code)
        self.assertLess(code.index("ReadyServerForPlayersAsync"), code.index("ServerConfig config = multiplay.ServerConfig"))
        self.assertIn("reservedClientIds.Count >= MaximumPlayers", code)
        self.assertIn("reservedClientIds.Add(request.ClientNetworkId)", code)
        self.assertIn("reservedClientIds.Add(request.ClientNetworkId)", code)
        self.assertIn("reservedClientIds.Remove(clientId)", code)
        self.assertIn("networkManager.OnClientDisconnectCallback += HandleClientDisconnected", code)

    def test_relay_host_limit_is_not_claimed_as_60_player_capacity(self):
        code = source("Assets/Scripts/Network/RoomRelayManager.cs")
        self.assertIn("RelayRoomLimit = 16", code)
        self.assertIn("capacity - 1", code)


    def test_mobile_performance_profile_adapts_to_device_memory(self):
        code = source("Assets/Scripts/Gameplay/MobilePerformanceBootstrap.cs")
        self.assertIn("SystemInfo.systemMemorySize", code)
        self.assertIn("Application.targetFrameRate = 30", code)
        self.assertIn("Application.targetFrameRate = 45", code)
        self.assertIn("Application.targetFrameRate = 60", code)
        self.assertIn("Application.lowMemory += HandleLowMemory", code)
        self.assertIn("QualitySettings.shadowDistance", code)
        builder = source("Assets/Editor/AaravaliWorldBuilder.cs")
        self.assertIn("GetComponent<MobilePerformanceBootstrap>()", builder)
        self.assertIn("AddComponent<MobilePerformanceBootstrap>", builder)

    def test_server_clamps_owner_peek_stance_input(self):
        code = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        self.assertIn("peekDirection = (sbyte)Mathf.Clamp(peek, -1, 1)", code)
        self.assertIn("PeekDirectionState.Value = peekDirection", code)

    def test_invalid_movement_rpc_is_throttled_without_refreshing_valid_input_timeout(self):
        code = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        self.assertIn("lastInputRpcAt", code)
        method = code[code.index("private void SubmitInputRpc"):code.index("private void Update")]
        self.assertLess(method.index("lastInputRpcAt = Time.time"), method.index("float.IsNaN(move.x)"))
        self.assertLess(method.index("float.IsNaN(move.x)"), method.index("lastInputReceivedAt = Time.time"))
        stance = code[code.index("private void SubmitStanceRpc"):code.index("public void ResetStanceForVehicle")]
        self.assertLess(stance.index("lastStanceReceivedAt = Time.time"), stance.index("health.IsEliminated.Value"))

    def test_movement_is_server_simulated_rate_limited_and_rejects_impossible_displacement(self):
        code = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        self.assertIn("[Rpc(SendTo.Server)]", code)
        self.assertIn("rpcParams.Receive.SenderClientId != OwnerClientId", code)
        self.assertIn("InputRpcInterval", code)
        self.assertIn("InputTimeout", code)
        self.assertIn("controller.Move", code)
        self.assertIn("ServerAntiCheatPolicy.IsMovementWithinBudget", code)
        self.assertIn("Reverted abnormal server movement displacement", code)

    def test_combat_validates_server_health_match_aim_fire_rate_and_reload(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("PlayerHealthArmorSystem selfHealth", code)
        self.assertIn("selfHealth.IsEliminated.Value", code)
        self.assertIn("MatchPhase.InProgress", code)
        self.assertIn("nextAllowedShot", code)
        self.assertIn("FireRequestRpcInterval", code)
        self.assertIn("MinimumAimVectorMagnitude", code)
        self.assertIn("reloadCompletesAt", code)
        self.assertIn("nextReloadRequestTime", code)
        self.assertIn("target.ApplyDamageServer", code)

    def test_vehicle_driver_identity_input_cadence_and_physics_speed_are_server_checked(self):
        code = source("Assets/Scripts/Gameplay/NetworkVehicleController.cs")
        self.assertIn("rpcParams.Receive.SenderClientId != DriverClientId.Value", code)
        self.assertIn("DriveRpcInterval", code)
        self.assertIn("DriveInputTimeout", code)
        self.assertIn("body.MovePosition", code)
        self.assertIn("planarVelocity", code)
        self.assertIn("maxAllowedVelocity", code)
        self.assertIn("health.IsEliminated.Value", code)
        self.assertIn("MatchPhase.InProgress", code)

    def test_loot_pickup_is_one_time_rate_limited_and_server_validated(self):
        code = source("Assets/Scripts/Gameplay/WorldLootPickup.cs")
        self.assertIn("NetworkVariable<bool> collected", code)
        self.assertIn("PickupRequestCooldown", code)
        self.assertIn("rpcParams.Receive.SenderClientId", code)
        self.assertIn("pickupRange", code)
        self.assertIn("playerHealth.IsEliminated.Value", code)
        self.assertIn("NetworkObject.Despawn(true)", code)

    def test_door_interaction_is_rate_limited_and_requires_alive_nearby_player(self):
        code = source("Assets/Scripts/Gameplay/NetworkDoorInteractable.cs")
        self.assertIn("InteractionCooldown", code)
        self.assertIn("rpcParams.Receive.SenderClientId", code)
        self.assertIn("interactionRange", code)
        self.assertIn("health.IsEliminated.Value", code)
        self.assertIn("ServerLineOfSight.HasClearPath", code)
        self.assertIn("IsOpen.Value = !IsOpen.Value", code)

    def test_replicated_player_kill_placement_and_team_values_are_bounded(self):
        code = source("Assets/Scripts/Network/PlayerStateSync.cs")
        self.assertIn("SquadAssignmentSystem.MaximumPlayers - 1", code)
        self.assertIn("Mathf.Clamp(placement, 0, SquadAssignmentSystem.MaximumPlayers)", code)
        self.assertIn("Mathf.Clamp(teamId, 0, SquadAssignmentSystem.MaximumPlayers)", code)

    def test_health_and_player_progression_stats_are_server_write_only(self):
        health = source("Assets/Scripts/Gameplay/PlayerHealthArmorSystem.cs")
        state = source("Assets/Scripts/Network/PlayerStateSync.cs")
        for field in ["Health", "Armor", "IsEliminated"]:
            self.assertIn("NetworkVariableWritePermission.Server", health)
        for field in ["Kills", "Placement", "IsAlive", "TeamId"]:
            self.assertIn("NetworkVariableWritePermission.Server", state)
        self.assertIn("if (IsServer)", state)
        self.assertIn("NetworkVariableWritePermission.Server", state)
        self.assertIn("Experience", state)
        self.assertIn("PlayerLevel", state)

    def test_multiplay_api_credentials_are_loaded_only_from_cloud_code_secret_manager(self):
        allocator = source("CloudCode/RocketScienceAllocator/Project/RocketScienceAllocator.cs")
        server_bootstrap = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        self.assertIn("#if UNITY_SERVER", server_bootstrap[:200])
        server_only_block = server_bootstrap.split("#if UNITY_SERVER", 1)[1].rsplit("#endif", 1)[0]
        client_shell = server_bootstrap.rsplit("#endif", 1)[1]
        self.assertIn("Authorization = new AuthenticationHeaderValue", server_only_block)
        self.assertNotIn("Authorization = new AuthenticationHeaderValue", client_shell)
        self.assertIn("gameApiClient.SecretManager.GetSecret", allocator)
        self.assertIn("ROCKET_SCIENCE_MULTIPLAY_API_KEY", allocator)
        client_sources = "\\n".join(path.read_text(encoding="utf-8", errors="replace")
                                     for path in (ROOT / "Assets/Scripts").rglob("*.cs")
                                     if path.name != "DedicatedServerBootstrap.cs")
        self.assertNotIn("ROCKET_SCIENCE_MULTIPLAY_API_KEY", client_sources)
        self.assertNotIn("Authorization = new AuthenticationHeaderValue", client_sources)


    def test_direct_dedicated_server_transport_requires_dtls_certificates(self):
        server = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        client = source("Assets/Scripts/Network/MatchmakerClient.cs")
        self.assertIn("ARAVALI_SERVER_CERTIFICATE_PEM", server)
        self.assertIn("ARAVALI_SERVER_PRIVATE_KEY_PEM", server)
        self.assertIn("transport.SetServerSecrets", server)
        self.assertIn("transport.UseEncryption = true", server)
        self.assertIn("refusing plaintext dedicated-server startup", server)
        self.assertIn("trustedServerCertificate", client)
        self.assertIn("transport.SetClientSecrets", client)
        self.assertIn("transport.UseEncryption = true", client)
        self.assertIn("refusing plaintext UDP", client)

    def test_server_gameplay_components_clamp_serialized_configuration(self):
        health = source("Assets/Scripts/Gameplay/PlayerHealthArmorSystem.cs")
        movement = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        vehicle = source("Assets/Scripts/Gameplay/NetworkVehicleController.cs")
        door = source("Assets/Scripts/Gameplay/NetworkDoorInteractable.cs")
        objective = source("Assets/Scripts/Gameplay/MissionObjectiveController.cs")
        wildlife = source("Assets/Scripts/Gameplay/WildlifeHabitatAgent.cs")
        loot = source("Assets/Scripts/Gameplay/WorldLootPickup.cs")
        self.assertIn("Mathf.Clamp(maximumHealth, 1, 5000)", health)
        self.assertIn("Mathf.Clamp(maximumArmor, 0, 5000)", health)
        self.assertIn("Mathf.Clamp(moveSpeed, 0.1f, 20f)", movement)
        self.assertIn("Mathf.Clamp(gravity, -50f, -1f)", movement)
        self.assertIn("Mathf.Clamp(driveSpeed, 1f, 40f)", vehicle)
        self.assertIn("Mathf.Clamp(enterDistance, 1f, 8f)", vehicle)
        self.assertIn("Mathf.Clamp(interactionRange, 0.5f, 8f)", door)
        self.assertIn("Mathf.Clamp(captureRadius, 2f, 100f)", objective)
        self.assertIn("Mathf.Clamp(fleeSpeed, 0.1f, 20f)", wildlife)
        self.assertIn("Mathf.Clamp(amount, 1, 500)", loot)
        self.assertIn("Invalid pickup type", loot)

    def test_failed_relay_room_creation_cleans_up_partial_host_and_lobby(self):
        code = source("Assets/Scripts/Network/RoomRelayManager.cs")
        create = code[code.index("public async Task<bool> CreateRoomAsync"):code.index("private async Task CleanupFailedRoomCreationAsync")]
        cleanup = code[code.index("private async Task CleanupFailedRoomCreationAsync"):code.index("private static bool TryLoadLobbyScene")]
        self.assertIn("await CleanupFailedRoomCreationAsync()", create)
        self.assertIn("manager.OnClientDisconnectCallback -= HandleNetworkDisconnect", cleanup)
        self.assertIn("if (manager.IsListening) manager.Shutdown()", cleanup)
        self.assertIn("DeleteLobbyAsync(lobbyId)", cleanup)
        self.assertIn("currentLobby = null", cleanup)
        self.assertIn("isLobbyHost = false", cleanup)

    def test_objective_recapture_adds_to_cumulative_points(self):
        code = source("Assets/Scripts/Gameplay/MissionObjectiveController.cs")
        self.assertIn("ObjectivePoints.Value = Mathf.Clamp(ObjectivePoints.Value + 5, 0, 1000000)", code)
        self.assertNotIn("ObjectivePoints.Value = 5;", code)

    def test_objective_capture_pauses_when_overlap_query_is_saturated(self):
        code = source("Assets/Scripts/Gameplay/MissionObjectiveController.cs")
        query = code.index("int count = Physics.OverlapSphereNonAlloc")
        guard = code.index("if (count >= overlaps.Length)", query)
        squad_scan = code.index("byte presentSquad = NeutralSquad", query)
        self.assertLess(guard, squad_scan)
        self.assertIn("capture paused for safety", code)
        self.assertIn("private const int MaxOverlaps = 48", code)

    def test_weapon_loadout_sanitizes_null_entries_and_server_limits(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("if (weaponLoadout[i] == null)", code)
        self.assertIn("Mathf.Clamp(settings.magazineCapacity, 1, 250)", code)
        self.assertIn("Mathf.Clamp(settings.shotsPerSecond, 0.1f, 30f)", code)
        self.assertIn("Mathf.Clamp(settings.maximumRange, 1f, 1000f)", code)
        self.assertIn("Mathf.Clamp(settings.damagePerShot, 0, 250)", code)

    def test_weapon_cooldown_array_is_initialized_without_undefined_reset(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("nextAllowedShotByWeapon = new float[weaponLoadout.Length]", code)
        self.assertNotIn("nextAllowedShot = 0f", code)

    def test_weapon_swap_does_not_reset_individual_weapon_fire_cooldowns(self):
        code = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("nextAllowedShotByWeapon", code)
        self.assertIn("nextAllowedShotByWeapon[activeWeaponIndex]", code)
        switch = code[code.index("private void SwitchWeaponRequestRpc"):code.index("public void AddReserveAmmoServer")]
        self.assertNotIn("nextAllowedShotByWeapon", switch)

    def test_combat_and_door_rpc_rate_limits_run_before_expensive_validation(self):
        combat = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        fire = combat[combat.index("private void FireRequestRpc"):combat.index("private void ReloadRequestRpc")]
        reload = combat[combat.index("private void ReloadRequestRpc"):combat.index("private void SwitchWeaponRequestRpc")]
        switch = combat[combat.index("private void SwitchWeaponRequestRpc"):combat.index("public void AddReserveAmmoServer")]
        door = source("Assets/Scripts/Gameplay/NetworkDoorInteractable.cs")
        toggle = door[door.index("private void ToggleRequestRpc"):door.index("private void Update")]
        self.assertLess(fire.index("nextFireRpcAt ="), fire.index("IsReloading.Value"))
        self.assertLess(reload.index("nextReloadRequestTime ="), reload.index("IsReloading.Value"))
        self.assertLess(switch.index("nextWeaponSwitchTime ="), switch.index("IsReloading.Value"))
        self.assertLess(toggle.index("nextInteractionAt[senderId] ="), toggle.index("ConnectedClients.TryGetValue"))

    def test_wildlife_does_not_flee_from_eliminated_players(self):
        code = source("Assets/Scripts/Gameplay/WildlifeHabitatAgent.cs")
        self.assertIn("health.IsEliminated.Value", code)
        self.assertIn("PlayerHealthArmorSystem health", code)

    def test_server_line_of_sight_fails_closed_when_nonalloc_buffer_is_full(self):
        helper = source("Assets/Scripts/Gameplay/ServerLineOfSight.cs")
        self.assertIn("RaycastHit[] Hits = new RaycastHit[64]", helper)
        self.assertIn("if (hitCount >= Hits.Length) return false", helper)

    def test_vehicle_entry_is_rate_limited_and_requires_line_of_sight(self):
        code = source("Assets/Scripts/Gameplay/NetworkVehicleController.cs")
        self.assertIn("EnterRequestCooldown", code)
        self.assertIn("nextEntryRequestAt", code)
        self.assertIn("ServerLineOfSight.HasClearPath", code)
        self.assertIn("MatchPhase.InProgress", code)
        self.assertIn("health.IsEliminated.Value", code)

    def test_player_cannot_move_fire_loot_or_toggle_doors_while_vehicle_capsule_is_disabled(self):
        movement = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        combat = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        loot = source("Assets/Scripts/Gameplay/WorldLootPickup.cs")
        doors = source("Assets/Scripts/Gameplay/NetworkDoorInteractable.cs")
        self.assertIn("!controller.enabled", movement)
        self.assertIn("!selfController.enabled", combat)
        self.assertIn("!playerController.enabled", loot)
        self.assertIn("!playerController.enabled", doors)


    def test_dedicated_server_admits_only_matchmaker_players_with_valid_unity_auth_jwt(self):
        server = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        client = source("Assets/Scripts/Network/MatchmakerClient.cs")
        self.assertIn("GetPayloadAllocationFromJsonAs<MatchmakingResults>", server)
        self.assertIn("results?.MatchProperties?.Players", server)
        self.assertIn("results.MatchId", server)
        self.assertIn("LoadExpectedMatchPlayersAsync(config.AllocationId)", server)
        self.assertIn("expectedPlayerIds.Contains(playerId)", server)
        self.assertIn("admittedPlayerIds.Contains(playerId)", server)
        self.assertIn("TryValidatePlayerToken", server)
        self.assertIn("RSASignaturePadding.Pkcs1", server)
        self.assertIn("HashAlgorithmName.SHA256", server)
        self.assertIn("PlayerAuthJwksUrl", server)
        self.assertIn("claims.iss", server)
        self.assertIn("claims.exp <= now", server)
        self.assertIn("claims.sub", server)
        self.assertIn("claims.project_id", server)
        self.assertIn("Application.cloudProjectId", server)
        self.assertIn('!string.Equals(claims.iss, PlayerAuthIssuer, StringComparison.Ordinal)', server)
        self.assertIn('!string.Equals(claims.sub, playerId, StringComparison.Ordinal)', server)
        self.assertIn("claims.exp <= 0", server)
        self.assertIn("issuer/subject claims fail closed instead of silently skipping checks", server)
        self.assertIn("AuthenticationService.Instance.AccessToken", client)
        self.assertIn("AuthenticationService.Instance.PlayerId", client)
        self.assertIn("NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(", client)
        self.assertIn("VerifyPlayerWithUnityAuthenticationAsync", server)
        self.assertIn("PlayerAuthUserResponse", server)
        self.assertIn("https://player-auth.services.api.unity.com/v1/users/", server)
        self.assertIn('request.Headers.Add("ProjectId", projectId)', server)
        self.assertIn("user.disabled", server)
        self.assertIn("PlayerAuthRequestGate", server)
        self.assertIn("PlayerAuthRateGate", server)
        self.assertIn("response.Pending = true", server)
        self.assertIn("pendingPlayerIds.Contains(playerId)", server)
        self.assertIn("NetworkConfig.ConnectionData = Array.Empty<byte>()", client)

    def test_reconnect_releases_authenticated_player_admission_slot(self):
        server = source("Assets/Scripts/Network/DedicatedServerBootstrap.cs")
        self.assertIn("authenticatedPlayerIdsByClientId.TryGetValue", server)
        self.assertIn("admittedPlayerIds.Remove(playerId)", server)
        self.assertIn("expectedMatchPlayersLoaded", server)


    def test_vehicle_damage_is_server_owned_and_combat_raycasts_damage_vehicle(self):
        vehicle = source("Assets/Scripts/Gameplay/NetworkVehicleController.cs")
        combat = source("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("NetworkVariable<int> VehicleHealth", vehicle)
        self.assertIn("NetworkVariable<bool> IsDisabled", vehicle)
        self.assertIn("public void ApplyDamageServer(int rawDamage, ulong attackerClientId", vehicle)
        self.assertIn("attackerState.RegisterKill()", vehicle)
        self.assertIn("if (!IsServer || !IsSpawned || IsDisabled.Value", vehicle)
        self.assertIn("occupantHealth.ApplyDamageServer(35)", vehicle)
        self.assertIn("vehicleTarget.ApplyDamageServer", combat)

    def test_interaction_line_of_sight_ignores_observer_colliders_and_checks_nearest_hit(self):
        helper = source("Assets/Scripts/Gameplay/ServerLineOfSight.cs")
        for relative in ["WorldLootPickup.cs", "NetworkDoorInteractable.cs", "NetworkVehicleController.cs"]:
            self.assertIn("ServerLineOfSight.HasClearPath", source("Assets/Scripts/Gameplay/" + relative))
        self.assertIn("hitTransform.IsChildOf(observer)", helper)
        self.assertIn("nearestTransform == target || nearestTransform.IsChildOf(target)", helper)
        self.assertIn("QueryTriggerInteraction.Ignore", helper)


    def test_eliminated_players_cannot_move_or_drive_vehicles(self):
        movement = source("Assets/Scripts/Gameplay/NetworkPlayerMovement.cs")
        vehicle = source("Assets/Scripts/Gameplay/NetworkVehicleController.cs")
        self.assertIn("health.IsEliminated.Value", movement)
        self.assertIn("driverHealth.IsEliminated.Value", vehicle)
        self.assertIn("ResetStanceForVehicle()", vehicle)
        self.assertIn("public void ResetStanceForVehicle()", movement)
        self.assertIn("matchState.Phase.Value != MatchPhase.InProgress", vehicle)
        self.assertIn("ReleaseDriver()", vehicle)


if __name__ == "__main__":
    unittest.main(verbosity=2)

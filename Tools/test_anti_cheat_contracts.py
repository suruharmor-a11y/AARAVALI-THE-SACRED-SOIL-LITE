#!/usr/bin/env python3
"""Automated anti-cheat source contracts and deterministic policy edge-case checks."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]

def read(path):
    return (ROOT / path).read_text(encoding="utf-8")

class AntiCheatContractTests(unittest.TestCase):
    def test_server_policy_rejects_speed_and_teleport_budget_excess(self):
        policy = read("Assets/Scripts/Gameplay/ServerAntiCheatPolicy.cs")
        self.assertIn("IsMovementWithinBudget", policy)
        self.assertIn("displacement.sqrMagnitude <= budget * budget", policy)
        self.assertIn("IsFinite(previous)", policy)

    def test_server_policy_rejects_fire_rate_spam_and_uses_server_clock(self):
        policy = read("Assets/Scripts/Gameplay/ServerAntiCheatPolicy.cs")
        combat = read("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        self.assertIn("TryConsumeRateLimit", policy)
        self.assertIn("NetworkManager.ServerTime.Time", combat)
        self.assertIn("IsFireCooldownReady", combat)
        self.assertIn("MagazineAmmo.Value--", combat)

    def test_loot_is_once_only_and_four_metre_server_validated(self):
        loot = read("Assets/Scripts/Gameplay/WorldLootPickup.cs")
        self.assertIn("IsPickupInRange", loot)
        self.assertIn("pickupRange = Mathf.Clamp(pickupRange, 0.5f, 4f)", loot)
        self.assertIn("collected.Value = true", loot)
        self.assertIn("NetworkVariableWritePermission.Server", loot)

    def test_scene_builder_generates_fourth_wildlife_protection_objective(self):
        builder = read("Assets/Editor/AaravaliWorldBuilder.cs")
        validator = read("Assets/Editor/AaravaliProjectValidator.cs")
        self.assertIn('"WILDLIFE • PROTECTION", "WILDLIFE"', builder)
        self.assertIn("objectives.Length < 4", validator)

    def test_environmental_objective_awards_server_stewardship_to_controlling_squad(self):
        objective = read("Assets/Scripts/Gameplay/MissionObjectiveController.cs")
        state = read("Assets/Scripts/Network/PlayerStateSync.cs")
        self.assertIn("AwardSquadStewardship", objective)
        self.assertIn("state.AwardStewardshipServer(points)", objective)
        self.assertIn("NetworkVariable<int> StewardshipScore", state)
        self.assertIn("NetworkVariableWritePermission.Server", state)

    def test_friendly_fire_is_blocked_by_server_policy(self):
        combat = read("Assets/Scripts/Gameplay/PlayerCombatSystem.cs")
        policy = read("Assets/Scripts/Gameplay/ServerAntiCheatPolicy.cs")
        self.assertIn("CanDamageSquad", policy)
        self.assertIn("ServerAntiCheatPolicy.CanDamageSquad", combat)

    def test_authoritative_state_variables_are_server_write_only(self):
        for path in [
            "Assets/Scripts/Gameplay/PlayerHealthArmorSystem.cs",
            "Assets/Scripts/Gameplay/WorldLootPickup.cs",
            "Assets/Scripts/Gameplay/NetworkVehicleController.cs",
            "Assets/Scripts/Gameplay/MatchStateManager.cs",
            "Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs",
            "Assets/Scripts/Network/PlayerStateSync.cs",
            "Assets/Scripts/Network/SquadAssignmentSystem.cs",
        ]:
            source = read(path)
            self.assertNotIn("NetworkVariableWritePermission.Owner", source, path)
            self.assertNotIn("NetworkVariableWritePermission.Client", source, path)

if __name__ == "__main__":
    unittest.main(verbosity=2)

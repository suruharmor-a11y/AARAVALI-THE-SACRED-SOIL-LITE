using Aaravali.Lite.Network;
using Aaravali.Lite.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.UI
{
    /// <summary>
    /// Lightweight HUD presenter. Assign TMP labels in the Inspector and place it in the gameplay scene.
    /// The HUD observes replicated state only; it never writes gameplay NetworkVariables.
    /// </summary>
    public sealed class BattleRoyaleHUD : MonoBehaviour
    {
        [Header("Match")]
        [SerializeField] private TMP_Text phaseLabel;
        [SerializeField] private TMP_Text aliveLabel;
        [SerializeField] private TMP_Text countdownLabel;
        [SerializeField] private TMP_Text winnerLabel;

        [Header("Local Player")]
        [SerializeField] private TMP_Text healthLabel;
        [SerializeField] private TMP_Text armorLabel;
        [SerializeField] private TMP_Text ammoLabel;
        [SerializeField] private TMP_Text weaponLabel;
        [SerializeField] private TMP_Text killsLabel;
        [SerializeField] private TMP_Text squadLabel;
        [SerializeField] private TMP_Text placementLabel;

        private MatchStateManager match;
        private PlayerHealthArmorSystem health;
        private PlayerCombatSystem combat;
        private PlayerStateSync playerState;
        private SquadAssignmentSystem squadAssignment;
        private ulong boundPlayerNetworkObjectId = ulong.MaxValue;
        private MissionObjectiveController[] missionObjectives;
        private BattleRoyaleZoneController safeZone;

        private void Update()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                Set(phaseLabel, "DISCONNECTED");
                Set(aliveLabel, "--");
                Set(countdownLabel, string.Empty);
                Set(healthLabel, "--");
                Set(armorLabel, "--");
                Set(ammoLabel, "--");
                Set(weaponLabel, "--");
                Set(killsLabel, "--");
                Set(squadLabel, "--");
                Set(placementLabel, "--");
                return;
            }

            if (match == null) match = FindFirstObjectByType<MatchStateManager>();
            if (match != null)
            {
                if (safeZone == null) safeZone = FindFirstObjectByType<BattleRoyaleZoneController>();
                if (missionObjectives == null || missionObjectives.Length == 0)
                    missionObjectives = FindObjectsByType<MissionObjectiveController>(FindObjectsSortMode.None);
                int securedSites = 0;
                int missionPoints = 0;
                string captureStatus = string.Empty;
                if (missionObjectives != null)
                    foreach (MissionObjectiveController objective in missionObjectives)
                    {
                        if (objective == null) continue;
                        missionPoints += objective.ObjectivePoints.Value;
                        if (objective.ControllingSquad.Value != MissionObjectiveController.NeutralSquad)
                            securedSites++;
                        else if (objective.CaptureProgress.Value > 0f)
                            captureStatus = $" | {objective.ObjectiveName}: {objective.CaptureProgress.Value:P0}";
                    }
                string zoneStatus = safeZone != null ? $" | SAFE ZONE: {safeZone.Radius.Value:0}m" : string.Empty;
                Set(phaseLabel, PhaseText(match.Phase.Value) +
                    $" | SITES: {securedSites}/4 | MISSION PTS: {missionPoints}" + captureStatus + zoneStatus);
                Set(aliveLabel, $"ALIVE: {match.AlivePlayers.Value}");
                Set(countdownLabel, match.Phase.Value == MatchPhase.Starting
                    ? match.Countdown.Value.ToString() : match.Phase.Value == MatchPhase.Warmup
                        ? "WARMUP " + match.WarmupCountdown.Value + "s" : string.Empty);
                Set(winnerLabel, match.Phase.Value == MatchPhase.Finished
                    ? (match.WinnerClientId.Value == ulong.MaxValue ? "MATCH FINISHED" :
                        $"WINNER: PLAYER {match.WinnerClientId.Value + 1}") : string.Empty);
            }

            NetworkObject local = NetworkManager.Singleton.LocalClient != null
                ? NetworkManager.Singleton.LocalClient.PlayerObject : null;
            if (local == null)
            {
                Set(healthLabel, "HP: --");
                Set(armorLabel, "ARMOR: --");
                Set(ammoLabel, "AMMO: --");
                Set(weaponLabel, "WEAPON: --");
                Set(killsLabel, "KILLS: --");
                Set(squadLabel, "SQUAD: --");
                Set(placementLabel, "PLACE: --");
                return;
            }

            if (boundPlayerNetworkObjectId != local.NetworkObjectId)
            {
                boundPlayerNetworkObjectId = local.NetworkObjectId;
                health = local.GetComponent<PlayerHealthArmorSystem>();
                combat = local.GetComponent<PlayerCombatSystem>();
                playerState = local.GetComponent<PlayerStateSync>();
                squadAssignment = local.GetComponent<SquadAssignmentSystem>();
            }

            Set(healthLabel, health != null ? $"HP: {health.Health.Value}" : "HP: --");
            Set(armorLabel, health != null ? $"ARMOR: {health.Armor.Value}" : "ARMOR: --");
            Set(ammoLabel, combat != null
                ? $"AMMO: {combat.MagazineAmmo.Value} / {combat.ReserveAmmo.Value}" : "AMMO: --");
            Set(weaponLabel, combat != null ? $"WEAPON: {combat.CurrentWeaponName}" : "WEAPON: --");
            Set(killsLabel, playerState != null ? $"KILLS: {playerState.Kills.Value}" : "KILLS: --");
            Set(squadLabel, squadAssignment != null && squadAssignment.SquadId.Value < GameModeRules.MaximumTeams(GameModeRules.SelectedMode)
                ? $"SQUAD: {squadAssignment.SquadId.Value + 1}/{GameModeRules.MaximumTeams(GameModeRules.SelectedMode)}" : "SQUAD: --");
            Set(placementLabel, playerState != null && playerState.Placement.Value > 0
                ? $"PLACE: #{playerState.Placement.Value}" : "PLACE: --");
        }

        private static string PhaseText(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Waiting: return "WAITING FOR PLAYERS";
                case MatchPhase.Starting: return "MATCH STARTING";
                case MatchPhase.Warmup: return "PRE-MATCH WARMUP";
                case MatchPhase.InProgress: return "IN BATTLE";
                case MatchPhase.Finished: return "MATCH FINISHED";
                default: return phase.ToString().ToUpperInvariant();
            }
        }

        private static void Set(TMP_Text target, string value)
        {
            if (target != null && target.text != value) target.text = value;
        }
    }
}

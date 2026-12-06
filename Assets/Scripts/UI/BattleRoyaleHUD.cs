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

        private MatchStateManager match;
        private PlayerHealthArmorSystem health;
        private PlayerCombatSystem combat;
        private PlayerStateSync playerState;
        private ulong boundPlayerId = ulong.MaxValue;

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
                return;
            }

            if (match == null) match = FindFirstObjectByType<MatchStateManager>();
            if (match != null)
            {
                Set(phaseLabel, PhaseText(match.Phase.Value));
                Set(aliveLabel, $"ALIVE: {match.AlivePlayers.Value}");
                Set(countdownLabel, match.Phase.Value == MatchPhase.Starting
                    ? match.Countdown.Value.ToString() : string.Empty);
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
                return;
            }

            if (boundPlayerId != local.OwnerClientId)
            {
                boundPlayerId = local.OwnerClientId;
                health = local.GetComponent<PlayerHealthArmorSystem>();
                combat = local.GetComponent<PlayerCombatSystem>();
                playerState = local.GetComponent<PlayerStateSync>();
            }

            Set(healthLabel, health != null ? $"HP: {health.Health.Value}" : "HP: --");
            Set(armorLabel, health != null ? $"ARMOR: {health.Armor.Value}" : "ARMOR: --");
            Set(ammoLabel, combat != null
                ? $"AMMO: {combat.MagazineAmmo.Value} / {combat.ReserveAmmo.Value}" : "AMMO: --");
            Set(weaponLabel, combat != null ? $"WEAPON: {combat.CurrentWeaponName}" : "WEAPON: --");
            Set(killsLabel, playerState != null ? $"KILLS: {playerState.Kills.Value}" : "KILLS: --");
        }

        private static string PhaseText(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Waiting: return "WAITING FOR PLAYERS";
                case MatchPhase.Starting: return "MATCH STARTING";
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

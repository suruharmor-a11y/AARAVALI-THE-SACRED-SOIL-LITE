using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Server-authoritative Jal, Zameen, Jungle squad capture objective.</summary>
    [DisallowMultipleComponent]
    public sealed class MissionObjectiveController : NetworkBehaviour
    {
        public const byte NeutralSquad = byte.MaxValue;
        private const int MaxOverlaps = 48;

        [SerializeField] private string objectiveName = "JAL";
        [SerializeField, Min(2f)] private float captureRadius = 24f;
        [SerializeField, Min(1f)] private float captureSeconds = 18f;
        [SerializeField, Min(0.1f)] private float scoreInterval = 5f;

        public readonly NetworkVariable<byte> ControllingSquad = new(
            NeutralSquad, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> CaptureProgress = new(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> ObjectivePoints = new(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public string ObjectiveName => objectiveName;
        private readonly Collider[] overlaps = new Collider[MaxOverlaps];
        private float nextScoreTime;
        private byte capturingSquad = NeutralSquad;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            captureRadius = Mathf.Clamp(captureRadius, 2f, 100f);
            captureSeconds = Mathf.Clamp(captureSeconds, 1f, 300f);
            scoreInterval = Mathf.Clamp(scoreInterval, 0.5f, 120f);
            ControllingSquad.Value = NeutralSquad;
            CaptureProgress.Value = 0f;
            ObjectivePoints.Value = 0;
            capturingSquad = NeutralSquad;
            nextScoreTime = Time.time + scoreInterval;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;
            int count = Physics.OverlapSphereNonAlloc(transform.position, captureRadius, overlaps,
                ~0, QueryTriggerInteraction.Ignore);
            // A saturated NonAlloc buffer means nearby players may have been omitted.
            // Never award/capture an objective from a partial view of the area.
            if (count >= overlaps.Length)
            {
                Debug.LogWarning($"Objective {objectiveName}: overlap buffer saturated; capture paused for safety.");
                return;
            }

            byte presentSquad = NeutralSquad;
            bool contested = false;

            for (int i = 0; i < count; i++)
            {
                Collider hit = overlaps[i];
                if (hit == null) continue;
                NetworkObject player = hit.GetComponentInParent<NetworkObject>();
                if (player == null || !player.IsPlayerObject || !player.IsSpawned) continue;
                PlayerHealthArmorSystem health = player.GetComponent<PlayerHealthArmorSystem>();
                SquadAssignmentSystem squad = player.GetComponent<SquadAssignmentSystem>();
                if (health == null || health.IsEliminated.Value || squad == null ||
                    squad.SquadId.Value >= GameModeRules.MaximumTeams(GameModeRules.SelectedMode)) continue;

                byte squadId = squad.SquadId.Value;
                if (presentSquad == NeutralSquad) presentSquad = squadId;
                else if (presentSquad != squadId) { contested = true; break; }
            }

            if (contested || presentSquad == NeutralSquad)
            {
                if (ControllingSquad.Value == NeutralSquad)
                {
                    CaptureProgress.Value = Mathf.Max(0f, CaptureProgress.Value - Time.deltaTime * 2f);
                    if (CaptureProgress.Value <= 0f) capturingSquad = NeutralSquad;
                }
                return;
            }

            if (ControllingSquad.Value == presentSquad)
            {
                capturingSquad = NeutralSquad;
                CaptureProgress.Value = 1f;
                if (Time.time >= nextScoreTime)
                {
                    ObjectivePoints.Value = Mathf.Clamp(ObjectivePoints.Value + 1, 0, 1000000);
                    nextScoreTime = Time.time + scoreInterval;
                }
                return;
            }

            if (capturingSquad != presentSquad)
            {
                capturingSquad = presentSquad;
                CaptureProgress.Value = 0f;
            }

            CaptureProgress.Value = Mathf.Min(1f, CaptureProgress.Value + Time.deltaTime / captureSeconds);
            if (CaptureProgress.Value >= 1f)
            {
                ControllingSquad.Value = presentSquad;
                capturingSquad = NeutralSquad;
                CaptureProgress.Value = 1f;
                ObjectivePoints.Value = Mathf.Clamp(ObjectivePoints.Value + 5, 0, 1000000);
                nextScoreTime = Time.time + scoreInterval;
                Debug.Log($"Mission objective captured: {objectiveName} by Squad {presentSquad + 1}.");
            }
        }

        private void AwardSquadStewardship(byte squadId, int points)
        {
            if (!IsServer || NetworkManager.Singleton == null || squadId >= GameModeRules.MaximumTeams(GameModeRules.SelectedMode)) return;
            foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
            {
                NetworkObject player = client.PlayerObject;
                if (player == null || !player.IsSpawned) continue;
                SquadAssignmentSystem squad = player.GetComponent<SquadAssignmentSystem>();
                PlayerStateSync state = player.GetComponent<PlayerStateSync>();
                PlayerHealthArmorSystem health = player.GetComponent<PlayerHealthArmorSystem>();
                if (squad != null && state != null && health != null &&
                    !health.IsEliminated.Value && squad.SquadId.Value == squadId)
                    state.AwardStewardshipServer(points);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, captureRadius);
        }
    }
}
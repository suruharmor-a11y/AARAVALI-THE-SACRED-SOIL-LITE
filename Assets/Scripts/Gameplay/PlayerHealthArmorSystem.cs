using System;
using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public sealed class PlayerHealthArmorSystem : NetworkBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 100;
        [SerializeField, Min(0)] private int maximumArmor = 100;
        public readonly NetworkVariable<int> Health = new(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Armor = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> IsEliminated = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public event Action Eliminated;
        public int MaximumHealth => maximumHealth;
        public int MaximumArmor => maximumArmor;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                maximumHealth = Mathf.Clamp(maximumHealth, 1, 5000);
                maximumArmor = Mathf.Clamp(maximumArmor, 0, 5000);
                Health.Value = maximumHealth;
                Armor.Value = 0;
                IsEliminated.Value = false;
                PlayerStateSync state = GetComponent<PlayerStateSync>();
                if (state != null) state.SetAlive(true);
            }
            IsEliminated.OnValueChanged += OnEliminatedChanged;
        }

        public override void OnNetworkDespawn()
        {
            IsEliminated.OnValueChanged -= OnEliminatedChanged;
        }

        public void ApplyDamageServer(int rawDamage)
        {
            if (!IsServer || IsEliminated.Value || rawDamage <= 0) return;

            int absorbed = Mathf.Min(Armor.Value, Mathf.CeilToInt(rawDamage * 0.65f));
            Armor.Value = Mathf.Max(0, Armor.Value - absorbed);
            int healthDamage = Mathf.Max(0, rawDamage - absorbed);
            Health.Value = Mathf.Max(0, Health.Value - healthDamage);

            if (Health.Value == 0)
            {
                IsEliminated.Value = true;
                PlayerStateSync state = GetComponent<PlayerStateSync>();
                if (state != null) state.SetAlive(false);
            }
        }

        public void RespawnServer()
        {
            if (!IsServer || !IsSpawned) return;
            Health.Value = maximumHealth;
            Armor.Value = 0;
            damageContributors.Clear();
            IsEliminated.Value = false;
            PlayerStateSync state = GetComponent<PlayerStateSync>();
            if (state != null) state.SetAlive(true);
        }

        public void AddArmorServer(int amount)
        {
            if (IsServer && !IsEliminated.Value && amount > 0)
                Armor.Value = Mathf.Clamp(Armor.Value + amount, 0, maximumArmor);
        }

        public void AddHealthServer(int amount)
        {
            if (IsServer && !IsEliminated.Value && amount > 0)
                Health.Value = Mathf.Clamp(Health.Value + amount, 0, maximumHealth);
        }

        private void OnEliminatedChanged(bool previous, bool current)
        {
            if (current) Eliminated?.Invoke();
        }
    }
}

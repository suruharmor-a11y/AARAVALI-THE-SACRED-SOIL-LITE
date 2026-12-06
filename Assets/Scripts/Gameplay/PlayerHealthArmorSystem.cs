using System;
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

        public override void OnNetworkSpawn()
        {
            if (IsServer) { Health.Value = maximumHealth; Armor.Value = 0; IsEliminated.Value = false; }
            IsEliminated.OnValueChanged += OnEliminatedChanged;
        }

        public override void OnNetworkDespawn()
        {
            IsEliminated.OnValueChanged -= OnEliminatedChanged;
        }

        public void ApplyDamageServer(int rawDamage)
        {
            if (!IsServer || IsEliminated.Value || rawDamage <= 0) return;
            int remaining = rawDamage;
            int absorbed = Mathf.Min(Armor.Value, Mathf.CeilToInt(remaining * 0.65f));
            Armor.Value = Mathf.Max(0, Armor.Value - absorbed);
            remaining = Mathf.Max(0, remaining - absorbed);
            Health.Value = Mathf.Max(0, Health.Value - remaining);
            if (Health.Value == 0) IsEliminated.Value = true;
        }

        public void AddArmorServer(int amount)
        {
            if (IsServer && !IsEliminated.Value && amount > 0)
                Armor.Value = Mathf.Clamp(Armor.Value + amount, 0, maximumArmor);
        }

        private void OnEliminatedChanged(bool previous, bool current)
        {
            if (current) Eliminated?.Invoke();
        }
    }
}
using System;
using System.Collections.Generic;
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
        private readonly Dictionary<ulong,int> damageContributors = new Dictionary<ulong,int>();

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                maximumHealth = Mathf.Clamp(maximumHealth, 1, 5000);
                maximumArmor = Mathf.Clamp(maximumArmor, 0, 5000);
                Health.Value=maximumHealth;Armor.Value=0;IsEliminated.Value=false;damageContributors.Clear();
                PlayerStateSync state=GetComponent<PlayerStateSync>();if(state!=null)state.SetAlive(true);
            }
            IsEliminated.OnValueChanged+=OnEliminatedChanged;
        }
        public override void OnNetworkDespawn(){IsEliminated.OnValueChanged-=OnEliminatedChanged;}

        public void ApplyDamageServer(int rawDamage,ulong attackerClientId=ulong.MaxValue)
        {
            if(!IsServer||IsEliminated.Value||rawDamage<=0)return;
            int absorbed=Mathf.Min(Armor.Value,Mathf.CeilToInt(rawDamage*.65f));
            Armor.Value=Mathf.Max(0,Armor.Value-absorbed);
            int healthDamage=Mathf.Max(0,rawDamage-absorbed);
            Health.Value=Mathf.Max(0,Health.Value-healthDamage);
            if(attackerClientId!=ulong.MaxValue&&attackerClientId!=OwnerClientId)
            {
                damageContributors.TryGetValue(attackerClientId,out int previous);
                damageContributors[attackerClientId]=Mathf.Clamp(previous+rawDamage,0,1000000);
                if(NetworkManager.Singleton!=null&&NetworkManager.Singleton.ConnectedClients.TryGetValue(attackerClientId,out NetworkClient attacker)&&attacker.PlayerObject!=null)
                {
                    PlayerStateSync attackerState=attacker.PlayerObject.GetComponent<PlayerStateSync>();
                    if(attackerState!=null)attackerState.RecordDamageServer(rawDamage);
                }
            }
            if(Health.Value==0)
            {
                IsEliminated.Value = true;
                PlayerStateSync state=GetComponent<PlayerStateSync>();if(state!=null)state.SetAlive(false);
                AwardAssistContributors(attackerClientId);
            }
        }

        private void AwardAssistContributors(ulong finalAttacker)
        {
            if(!IsServer||NetworkManager.Singleton==null)return;
            foreach(KeyValuePair<ulong,int> entry in damageContributors)
            {
                if(entry.Key==finalAttacker||entry.Value<20)continue;
                if(NetworkManager.Singleton.ConnectedClients.TryGetValue(entry.Key,out NetworkClient client)&&client.PlayerObject!=null)
                {
                    PlayerStateSync state=client.PlayerObject.GetComponent<PlayerStateSync>();
                    if(state!=null)state.RegisterAssistServer();
                }
            }
            damageContributors.Clear();
        }

        public void RespawnServer()
        {
            if(!IsServer||!IsSpawned)return;
            Health.Value=maximumHealth;Armor.Value=0;damageContributors.Clear();IsEliminated.Value=false;
            PlayerStateSync state=GetComponent<PlayerStateSync>();if(state!=null)state.SetAlive(true);
        }
        public void AddArmorServer(int amount){if(IsServer&&!IsEliminated.Value&&amount>0)Armor.Value=Mathf.Clamp(Armor.Value+amount,0,maximumArmor);}
        public void AddHealthServer(int amount){if(IsServer&&!IsEliminated.Value&&amount>0)Health.Value=Mathf.Clamp(Health.Value+amount,0,maximumHealth);}
        private void OnEliminatedChanged(bool previous,bool current){if(current)Eliminated?.Invoke();}
    }
}
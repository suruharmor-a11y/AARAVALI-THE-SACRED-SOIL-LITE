using System.Collections.Generic;
using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Server-authoritative 4v4 arena score limit and timed three-second respawns.</summary>
    public sealed class ArenaTdmMatchController : NetworkBehaviour
    {
        public readonly NetworkVariable<int> TeamOneKills = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> TeamTwoKills = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> WarmupSeconds = new(10, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> WinningTeam = new(byte.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly Dictionary<ulong,float> respawnAt = new Dictionary<ulong,float>();
        private readonly HashSet<ulong> observedEliminations = new HashSet<ulong>();
        private float nextTick;
        private float nextWarmupAt;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            TeamOneKills.Value=0;TeamTwoKills.Value=0;WarmupSeconds.Value=10;WinningTeam.Value=byte.MaxValue;nextWarmupAt=Time.time+1f;
        }

        public void RegisterKillServer(byte squadId)
        {
            if(!IsServer||WinningTeam.Value!=byte.MaxValue||squadId>1)return;
            if(squadId==0)TeamOneKills.Value=Mathf.Clamp(TeamOneKills.Value+1,0,40);
            else TeamTwoKills.Value=Mathf.Clamp(TeamTwoKills.Value+1,0,40);
            if(TeamOneKills.Value>=40)WinningTeam.Value=0;
            else if(TeamTwoKills.Value>=40)WinningTeam.Value=1;
        }

        public void RequestPostMatchScene(string sceneName)
        {
            if (IsSpawned) PostMatchSceneRequestRpc(sceneName);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void PostMatchSceneRequestRpc(string sceneName)
        {
            if (!IsServer || WinningTeam.Value == byte.MaxValue || NetworkManager.Singleton == null ||
                NetworkManager.Singleton.SceneManager == null) return;
            bool allowed = sceneName == "02_Lobby" || sceneName == "04_Arena_Kumbhalgarh" ||
                sceneName == "05_Arena_Jaisamand" || sceneName == "06_Arena_Forest" ||
                sceneName == "07_Arena_Chittorgarh";
            if (!allowed || !Application.CanStreamedLevelBeLoaded(sceneName)) return;
            NetworkManager.Singleton.SceneManager.LoadScene(sceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void Update()
        {
            if(!IsServer||!IsSpawned||NetworkManager.Singleton==null||Time.time<nextTick)return;
            nextTick=Time.time+.25f;
            if(WarmupSeconds.Value>0){if(Time.time>=nextWarmupAt){WarmupSeconds.Value--;nextWarmupAt=Time.time+1f;}return;}
            if(WinningTeam.Value!=byte.MaxValue)return;
            foreach(NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
            {
                NetworkObject player=client.PlayerObject;if(player==null||!player.IsSpawned)continue;
                PlayerHealthArmorSystem health=player.GetComponent<PlayerHealthArmorSystem>();
                if(health==null)continue;
                if(health.IsEliminated.Value)
                {
                    if(!respawnAt.ContainsKey(client.ClientId))respawnAt[client.ClientId]=Time.time+3f;
                    else if(Time.time>=respawnAt[client.ClientId])
                    {
                        byte team=player.GetComponent<SquadAssignmentSystem>()!=null?player.GetComponent<SquadAssignmentSystem>().SquadId.Value:(byte)0;
                        int index=player.GetComponent<SquadAssignmentSystem>()!=null?player.GetComponent<SquadAssignmentSystem>().SquadMemberIndex.Value:0;
                        Transform spawn=GameObject.Find("TDM_Team"+(team+1)+"_Spawn_"+(index+1))?.transform;
                        if(spawn!=null)player.transform.SetPositionAndRotation(spawn.position,spawn.rotation);
                        health.RespawnServer();
                        respawnAt.Remove(client.ClientId);
                    }
                }
                else respawnAt.Remove(client.ClientId);
            }
        }
    }
}
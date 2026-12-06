# Unity source foundation added

This branch now includes initial runtime C# source under `Assets/Scripts`:
- Unity Services anonymous sign-in bootstrap.
- Server-write-only replicated player stats and alive state.
- Server-authoritative health/armor and elimination state.
- Server-side waiting/countdown/in-progress/finished match phase controller.
- Replicated shrinking battle-royale zone with server-side out-of-zone damage.

## Integration notes
1. Open with the Unity version recorded in `ProjectSettings/ProjectVersion.txt`.
2. Install packages from `Packages/manifest.json`.
3. Create a bootstrap GameObject and attach `UnityServicesBootstrap`; create a NetworkManager and configure the transport separately.
4. Add `NetworkObject` to networked player and match objects; register player prefabs in NetworkManager.
5. Add `NetworkObject`, `SphereCollider` (trigger), and `BattleRoyaleZoneController` to the zone object.
6. These scripts are an initial code foundation, not a complete playable game. Relay/Lobby UI, spawn flow, weapon validation, content, scenes, Android build, cloud deployment and multiplayer load testing remain separate acceptance gates.

No Unity Editor compile or Android build is claimed by this commit.


## Relay Lobby source

`RoomRelayManager` now provides a Relay-backed player-hosted room create flow, quick join filters for available slots and unstarted BR_LITE_RELAY rooms, host heartbeat, match-start index updates, and leave/cleanup handling. This path is capped at 16 players and still requires Unity Dashboard configuration plus real multi-device service testing. It is not the dedicated-server 60-player path.

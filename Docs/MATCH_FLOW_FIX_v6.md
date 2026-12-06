# Match-flow regression fix (v6)

The v5 scene spawner called `ServerStartMatch` from `OnNetworkSpawn`. Because the server loads the battle scene before all players have joined, this could immediately move `CurrentPhase` out of `Lobby`. `RoomNetworkManager.ApproveConnection` rejects new connections outside `Lobby`, so players attempting to join after the scene load could be refused.

The v6 source removes that automatic start. The server now keeps the phase at `Lobby` while players connect. The host's explicit Start Match action loads the battle scene; after Netcode's `OnLoadEventCompleted` callback confirms the network scene load has completed and synchronized scene NetworkObjects, the server starts the match and sets the initial connected-player count. A duplicate-start guard prevents repeated transitions.

The fix is source-reviewed and passed the included lightweight static validator. It has not yet been compiled or exercised in Unity; host/client play-mode verification remains mandatory.

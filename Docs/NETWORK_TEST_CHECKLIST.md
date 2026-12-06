# Online play-mode test checklist

Run in Unity 6000.0.28f1 after Package Manager resolution and first-open asset generation.

## Lobby and connection
- [ ] Configure Unity Dashboard Project ID and enable Authentication, Lobby, and Relay.
- [ ] Launch two separate clients; verify anonymous sign-in returns unique Player IDs.
- [ ] Host creates a Relay lobby; verify lobby code and Relay join code are shown.
- [ ] Client joins by lobby code; verify both clients connect and player objects spawn.
- [ ] Quick Join selects only BR_LITE_RELAY lobbies with available slots and MatchStarted=0.
- [ ] Quick Join returns a clear no-open-lobby status when no eligible lobby exists.
- [ ] Host starts match; verify scene load completes on connected clients before phase changes from Lobby.
- [ ] Verify additional connections are rejected after match start.

## Gameplay
- [ ] Server-authoritative movement, jump, crouch, prone, and parachute.
- [ ] Weapon fire rate, ammo, reload, server raycast, self-hit filtering, armor, headshots, kills, and death.
- [ ] Loot pickup distance, duplicate pickup rejection, and inventory capacity.
- [ ] Safe-zone damage and match timer.
- [ ] Vehicle driver assignment, input ownership, transform replication, exit, and disconnect cleanup.
- [ ] Winner, zero-survivor draw, player disconnect, and scene teardown.

## Release gates
- [ ] Android APK installs and runs on at least two physical Android devices.
- [ ] Linux dedicated server starts with correct build target, port, and Unity Services allocation integration.
- [ ] Real multi-machine load test at increasing player counts, up to 60 only if service quota and measured performance permit.

Do not mark a checkbox complete based only on static source inspection.

# Multiplayer Security Hardening

## Scope and security boundary

The dedicated server is the source of truth. Client memory, HUD values, local PlayerPrefs, client timestamps, and client-reported positions are never accepted as authoritative gameplay state. Netcode RPCs are requests only; server code resolves the sender's connected player object and checks state before mutating NetworkVariables or world objects.

This hardening reduces packet/state tampering and common speed, fire-rate, pickup, and interaction exploits. It cannot make a compromised client device trustworthy or guarantee prevention of aimbots, modified binaries, kernel-level cheats, denial-of-service, or vulnerabilities in Unity/hosting infrastructure. Do not describe this as tamper-proof anti-cheat.

## Enforced server-side controls

- **Health / armor / elimination:** Health, armor, and elimination NetworkVariables are server-write-only. Damage and healing methods reject non-server calls, dead players cannot receive combat actions, and the server determines elimination.
- **Kills / placement / team state:** PlayerStateSync stats are server-write-only. Kill, placement, alive, and team mutation methods execute only on the server.
- **Combat:** Owner-only fire/reload/switch RPCs. Server checks finite and near-unit aim vectors, live match phase, alive state, server muzzle origin, server raycasts, weapon range, server ammo, per-weapon fire cadence, reload completion, and switch cooldown. Fire RPC evaluation is rate-limited independently of weapon cadence.
- **Movement:** Owner-only input RPCs; finite input/yaw and magnitude checks; server simulation through CharacterController; server-enforced stance speeds, jump and rotation; movement and stance RPC cadence limits; stale input timeout; server-side planar displacement envelope with abnormal displacement rollback. No client position is accepted as truth.
- **Vehicles:** Server verifies connected sender is the current driver, player is alive, match is in progress, and enter distance/line of sight are valid. Drive input magnitude/cadence is checked; stale input brakes; server integrates acceleration, speed and rotation; abnormal horizontal Rigidbody velocity is clamped while preserving vertical collision response. Vehicle health/disabled state are server-write-only; server raycast hits damage the vehicle, and a destroyed occupied vehicle ejects the driver and applies server-side impact damage.
- **Loot:** One-time server-owned collected state, sender-to-player resolution, alive/range/line-of-sight checks (including allowing the pickup's own collider), server ammo/health/armor mutation, and per-pickup request cooldown.
- **Doors:** Sender-to-player resolution, alive/range/line-of-sight checks, per-client interaction cooldown applied before player/raycast validation, and server-owned replicated open state.
- **Configuration bounds:** Server startup clamps serialized health/armor, movement/gravity, vehicle speed/turn/entry range, door range/rotation, objective capture timing/radius, wildlife speeds/radius, loot amount/range, and weapon loadout values to bounded ranges. Invalid loot enum values fall back to a safe ammunition pickup.
- **Zone, match and objectives:** Existing safe-zone damage, match lifecycle/winner, squad assignment, and mission capture are computed on the server and replicated as read-only state.
- **Transport encryption:** Direct dedicated-server UDP now requires Unity Transport DTLS. The server loads `ARAVALI_SERVER_CERTIFICATE_PEM` and `ARAVALI_SERVER_PRIVATE_KEY_PEM` from server environment variables and refuses to start without them. The client requires a pinned public certificate TextAsset and matching `serverCommonName`, enables `UseEncryption`, and refuses plaintext fallback. Relay continues to use `dtls` in its RelayServerData.
- **Connection admission:** The server reads the expected Player IDs from the Rocket Science allocation payload's `MatchmakingResults` and requires its MatchId to equal the current server allocation ID. Before spawning a player, it verifies the Unity Authentication JWT signature against Unity's published RS256 JWKS, checks issuer/expiry/not-before, checks that the token subject is in this allocation's expected-player list, rejects duplicate concurrent Player IDs, and enforces the 60-slot reservation. The client sends the token and Player ID only after configuring DTLS; the server also calls Unity's authenticated Get Player API to confirm the token belongs to that Player ID and the account is not disabled. The token is never logged or stored persistently. Unity's Player Authentication API is rate-limited, so the server spaces lookups below 15 requests/second.
- **Credentials:** Rocket Science API key, fleet ID, build configuration and region are read from Unity Cloud Code Secret Manager. No provider API key is embedded in Assets/Scripts client code. Provider response bodies are not returned to clients or copied into logs.

## Unity Access Control requirement

The server's account-status check calls `GET https://player-auth.services.api.unity.com/v1/users/{PlayerId}` using the player's ID token and the project's `ProjectId`. If the project has a deny-by-default Access Control policy, allow this read route for authenticated players:

```json
{
  "Sid": "AllowMatchServerPlayerLookup",
  "Effect": "Allow",
  "Action": ["Read"],
  "Principal": "Player",
  "Resource": "urn:ugs:player-auth:/v1/users/**"
}
```

Do not grant broader Player Authentication permissions solely for this check. A 403 from the Get Player API causes connection approval to fail closed.

## Explicitly not implemented / not claimed

- The current world-loot implementation only grants ammo, health, and armor. There is currently no general item inventory, XP, account progression, or persistent player inventory/progression service in this repository. No client-writable XP value is exposed. Add progression only together with authenticated server-side persistence (for example a secured Cloud Code/player-data flow); do not award or persist XP locally.
- NGO server authority is not transport encryption. Relay uses its secured Relay transport path, but the direct dedicated-server UnityTransport UDP path must be separately configured and verified for authenticated encryption before claiming packet confidentiality/integrity against on-path attackers. Do not invent a custom cipher or assume server validation encrypts packets.
- The peer-hosted Relay room path is for private/friend testing only: its host is a player device and is not a trusted authority against a modified host. Use the dedicated-server Matchmaker path for competitive matches and rewards. The dedicated-server approval payload is sent only after UTP DTLS is enabled; NGO approval payloads are not independently encrypted/authenticated, so do not move this token flow to plaintext transports.
- No commercial anti-cheat SDK, binary attestation, kernel-level protection, lag-compensated server rewind, or machine-learning cheat detection is present.
- Unity Relay is a small-session path; the 60-player target requires the dedicated-server/Matchmaker hosting path and real load tests.
- The current source checks are static contracts only. They do not prove Unity compilation, network simulation, Android behavior, or production security.

## Direct dedicated-server DTLS setup

Follow [Docs/DEDICATED_SERVER_DTLS_SETUP.md](DEDICATED_SERVER_DTLS_SETUP.md) to create/pin the public certificate and inject the private key only into server environment secrets.

## Verification required before release

1. Compile all Unity scripts with the exact Unity 6 editor and pinned package set.
2. Run server/client multi-instance tests with malformed vectors, oversized movement input, rapid fire/reload/switch spam, duplicate pickup, distant/occluded pickup, door spam, unauthorized vehicle drive/exit, and vehicle collision impulses.
3. Generate or obtain a server certificate whose subject common name matches the client's `MatchmakerClient.serverCommonName`; pin its public certificate in the client `trustedServerCertificate` TextAsset. Inject the certificate and private key into the dedicated-server environment variables `ARAVALI_SERVER_CERTIFICATE_PEM` and `ARAVALI_SERVER_PRIVATE_KEY_PEM`. Keep the private key out of Git and all client builds.
4. Verify signed player admission with valid, expired, wrong-issuer, modified-signature, non-matchlisted and duplicate-player tokens. Verify slope/step movement, jump apex, crouch/prone, vehicle hill/impact behavior and packet loss to tune thresholds without false positives.
5. Confirm all player gameplay NetworkObjects use server-authoritative NetworkTransform/NetworkRigidbody settings and that clients cannot spawn/own authoritative gameplay objects.
6. Deploy Cloud Code secrets outside source control, verify provider key permissions/rotation, then test dedicated-server allocation and staged load (2, 8, 16, 32, 60).
7. Do not enable persistent XP/rewards until server-side account identity, idempotent reward ledger, replay protection and durable storage are implemented.


## JWT claim binding

Dedicated-server admission requires a valid RS256 signature, a positive unexpired `exp`, an exact Unity Player Authentication `iss`, and an exact `sub` matching the submitted Player ID. Missing issuer or subject claims are rejected. If the token includes `project_id`, it must match the linked Unity Cloud project. The server then independently verifies the token against Unity Player Authentication and checks the Matchmaker allocation allowlist. These source checks still require live negative/positive connection tests before release.


## Server-side anti-cheat policy helpers (2026-12)
- `ServerAntiCheatPolicy` centralizes finite-vector checks, server movement displacement budget, four-metre loot range, squad friendly-fire decision, authoritative fire cooldown and per-client request pacing.
- Player movement is simulated by the server and checked against the previous server position after each CharacterController step; impossible displacement is snapped back and logged.
- Fire cadence, reload completion and weapon-switch cooldowns use NGO `NetworkManager.ServerTime.Time`; magazine/reserve ammo and damage remain server-write-only.
- Loot distance is capped at 4 metres on the server, LOS is checked server-side, and the replicated collected flag prevents duplicate claims.
- Environmental objective capture and holding award server-side stewardship score to alive members of the controlling squad. The score is a server-write-only PlayerStateSync NetworkVariable.
- These are anti-cheat layers, not a claim that cheating is impossible. Production hardening still requires Unity compilation, dedicated-server runtime testing, network fuzz/load tests and monitoring.

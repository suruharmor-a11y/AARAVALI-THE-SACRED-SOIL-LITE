# Multiplayer Security Hardening

## Scope and security boundary

The dedicated server is the source of truth. Client memory, HUD values, local PlayerPrefs, client timestamps, and client-reported positions are never accepted as authoritative gameplay state. Netcode RPCs are requests only; server code resolves the sender's connected player object and checks state before mutating NetworkVariables or world objects.

This hardening reduces packet/state tampering and common speed, fire-rate, pickup, and interaction exploits. It cannot make a compromised client device trustworthy or guarantee prevention of aimbots, modified binaries, kernel-level cheats, denial-of-service, or vulnerabilities in Unity/hosting infrastructure. Do not describe this as tamper-proof anti-cheat.

## Enforced server-side controls

- **Health / armor / elimination:** Health, armor, and elimination NetworkVariables are server-write-only. Damage and healing methods reject non-server calls, dead players cannot receive combat actions, and the server determines elimination.
- **Kills / placement / team state:** PlayerStateSync stats are server-write-only. Kill, placement, alive, and team mutation methods execute only on the server.
- **Combat:** Owner-only fire/reload/switch RPCs. Server checks finite and near-unit aim vectors, live match phase, alive state, server muzzle origin, server raycasts, weapon range, server ammo, per-weapon fire cadence, reload completion, and switch cooldown. Fire RPC evaluation is rate-limited independently of weapon cadence.
- **Movement:** Owner-only input RPCs; finite input/yaw and magnitude checks; server simulation through CharacterController; server-enforced stance speeds, jump and rotation; movement and stance RPC cadence limits; stale input timeout; server-side planar displacement envelope with abnormal displacement rollback. No client position is accepted as truth.
- **Vehicles:** Server verifies connected sender is the current driver, player is alive, match is in progress, and enter distance is valid. Drive input magnitude/cadence is checked; stale input brakes; server integrates acceleration, speed and rotation; abnormal horizontal Rigidbody velocity is clamped while preserving vertical collision response.
- **Loot:** One-time server-owned collected state, sender-to-player resolution, alive/range/line-of-sight checks, server inventory/ammo/health/armor mutation, and per-pickup request cooldown.
- **Doors:** Sender-to-player resolution, alive/range/line-of-sight checks, per-client interaction cooldown, and server-owned replicated open state.
- **Zone, match and objectives:** Existing safe-zone damage, match lifecycle/winner, squad assignment, and mission capture are computed on the server and replicated as read-only state.
- **Credentials:** Rocket Science API key, fleet ID, build configuration and region are read from Unity Cloud Code Secret Manager. No provider API key is embedded in Assets/Scripts client code. Provider response bodies are not returned to clients or copied into logs.

## Explicitly not implemented / not claimed

- There is currently no XP, account progression, or persistent player inventory/progression service in this repository. No client-writable XP value is exposed. Add progression only together with authenticated server-side persistence (for example a secured Cloud Code/player-data flow); do not award or persist XP locally.
- NGO server authority is not transport encryption. Relay uses its secured Relay transport path, but the direct dedicated-server UnityTransport UDP path must be separately configured and verified for authenticated encryption before claiming packet confidentiality/integrity against on-path attackers. Do not invent a custom cipher or assume server validation encrypts packets.
- No commercial anti-cheat SDK, binary attestation, kernel-level protection, dedicated-server transport encryption verification, lag-compensated server rewind, or machine-learning cheat detection is present.
- Unity Relay is a small-session path; the 60-player target requires the dedicated-server/Matchmaker hosting path and real load tests.
- The current source checks are static contracts only. They do not prove Unity compilation, network simulation, Android behavior, or production security.

## Verification required before release

1. Compile all Unity scripts with the exact Unity 6 editor and pinned package set.
2. Run server/client multi-instance tests with malformed vectors, oversized movement input, rapid fire/reload/switch spam, duplicate pickup, distant/occluded pickup, door spam, unauthorized vehicle drive/exit, and vehicle collision impulses.
3. Verify slope/step movement, jump apex, crouch/prone, vehicle hill/impact behavior and packet loss to tune thresholds without false positives.
4. Confirm all player gameplay NetworkObjects use server-authoritative NetworkTransform/NetworkRigidbody settings and that clients cannot spawn/own authoritative gameplay objects.
5. Deploy Cloud Code secrets outside source control, verify provider key permissions/rotation, then test dedicated-server allocation and staged load (2, 8, 16, 32, 60).
6. Do not enable persistent XP/rewards until server-side account identity, idempotent reward ledger, replay protection and durable storage are implemented.

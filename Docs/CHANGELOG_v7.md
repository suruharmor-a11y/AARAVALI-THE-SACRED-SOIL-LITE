# AARAVALI LITE — v7 source fixes

## Changes
- Quick Join queries only lobbies with available slots, `BR_LITE_RELAY` game mode, and `MatchStarted=0`.
- Lobby data uses explicit indexes (`S1` for GameMode, `S2` for MatchStarted) so filters work.
- Match-start updates preserve the indexed MatchStarted field.
- Weapon fire RPC validates sender ownership, rejects dead shooters, uses a server-derived eye origin, clamps weapon parameters, and processes sorted server raycast hits while ignoring the shooter's own colliders.
- Weapon NetworkVariable event handlers are unsubscribed on network despawn.
- Expanded the static validator for lobby filters, indexed fields, weapon RPC ownership, server shot origin, and prefab replication.

## Validation
`python Tools/validate_project.py` passes for 25 C# files, required packages, scenes, balanced delimiters, lobby flow, indexed query fields, weapon RPC ownership, and server shot origin. The package manifest parses as JSON.

This is static source validation only. No Unity compilation, live UGS test, APK build, deployed dedicated server, physical-device test, or 60-client test is claimed.

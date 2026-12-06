# Release gates still requiring Unity/cloud execution

1. Open the project in Unity 6000.0.28f1; resolve Package Manager packages and inspect Console errors.
2. Let the first-open generator create prefabs/scenes, then inspect generated object references in the Editor.
3. Run host/client tests for authentication, Relay room creation, code join, spawn, movement, parachute, weapon/reload, loot, safe zone, vehicles, death, winner, and disconnect.
4. Configure Unity Dashboard project ID and enable Authentication, Lobby, Relay, and Multiplay Hosting.
5. Build and deploy the Linux dedicated server; implement the actual Multiplay allocation/matchmaking bridge for production.
6. Build the Android APK using the Aaravali Lite menu and test on at least two Android devices.
7. Run 60 independent clients across machines and measure CPU, RAM, bandwidth, tick rate, latency, and packet loss. The 60 connection cap is not a capacity result.
8. Replace primitive placeholder terrain/characters/vehicles/weapons/UI with final licensed assets and optimize for low-memory Android devices.

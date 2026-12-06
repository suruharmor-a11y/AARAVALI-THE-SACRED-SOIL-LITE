# AARAVALI LITE — Networking and Release Gates

## Two distinct network paths

- Client-hosted Relay is deliberately capped at 16 total players in the LITE source. It is a development/test path, not the production 60-player mode.
- The dedicated-server configuration exposes a 60-connection target cap. A configured cap is not evidence that one server can sustain 60 players.
- Production 60-player matchmaking still needs a deployed dedicated-server fleet, allocation/matchmaking integration, Unity Dashboard configuration, server build, telemetry, and independent multi-client load tests.

## Before release

1. Open with Unity `6000.0.28f1` and resolve packages.
2. Run the one-time Editor asset/scene generator and inspect the generated placeholder assets.
3. Compile in Unity and fix all Console errors.
4. Test two or more Android devices over real networks.
5. Load-test a dedicated server with independent clients and record CPU, RAM, bandwidth, tick rate, latency, and packet loss.
6. Build and install the Android APK. Do not call a source-only validation an Android build.

# Rocket Science hosting and Matchmaker setup

This folder contains a Cloud Code Matchmaker allocator. It is source only until deployed in the correct Unity project/environment and configured with a Rocket Science fleet.

## Required setup

1. Create a Multiplay by Rocket Science account and a fleet.
2. Upload a Linux Dedicated Server build produced by `Aaravali > Build Linux Dedicated Server`.
3. Create a build configuration and expose the game UDP port used by UnityTransport (default project setup must be aligned with the actual fleet port).
4. Create or select a region for the fleet.
5. Create an API key in the Rocket Science dashboard with Server Read and Server Write permissions.
6. Add a Unity Dashboard secret named `ROCKET_SCIENCE_MULTIPLAY_API_KEY` containing that API key. Never commit the key to Git.
7. Edit `Project/RocketScienceAllocator.cs`:
   - `FleetId`: Rocket Science fleet ID.
   - `BuildConfigId`: build configuration ID.
   - `DefaultRegionId`: default/fallback region ID.
   - Optional project/environment overrides only if the hosting project differs from the Unity Cloud Code execution context.
8. Publish the Cloud Code module from this project using Unity Cloud Code tooling.
9. In Unity Matchmaker, create the queue `AARAVALI_BR_60`, configure its player-count rules and use Cloud Code functions `Matchmaker_AllocateServer` and `Matchmaker_PollAllocation` for server allocation.
10. Configure the queue to accept the game's build/version and region attributes, then run a small test allocation before attempting 60 players.

## Allocation flow

- Unity client creates a Matchmaker ticket in queue `AARAVALI_BR_60`.
- Cloud Code `Matchmaker_AllocateServer` requests a Rocket Science allocation and returns its allocation ID.
- Cloud Code `Matchmaker_PollAllocation` polls until the allocation is fulfilled and returns the IPv4/game port.
- The client receives the assignment and connects using UnityTransport.
- The dedicated server reads its allocation/port configuration, starts NGO and enforces a hard 60-client cap.

## Important limitations

- Fleet ID, build configuration ID, region ID, API key, Unity project linkage and queue configuration are account-specific and intentionally left as setup values.
- The repository does not claim that a fleet has been created, a build uploaded, Cloud Code deployed, or a real allocation completed.
- A 60-client code cap is not proof of 60-player performance. Run staged load tests and monitor CPU, memory, bandwidth, packet loss and server tick rate.

# Step 3–6 integration status

Base: `7b0f83d81f44ca5141ba03bc42c8d9897adda10e`.

## Existing systems retained
The branch already contains the NGO player/combat/health/squad systems, server-side fire/movement/loot/vehicle validation, match state and shrinking zone, Relay/Direct-IP/Matchmaker bootstrap, 60 spawn points, generated menu/lobby/battle scenes, HUD controls/layout editor, wildlife agents, world loot, vehicles, and mobile performance defaults. Existing Android and Linux build workflow files are intentionally unchanged.

## Added integration layer
- `CharacterAttireManager`: Humanoid avatar and male/female body + attire prefab slots for Bhil-Meena, Mewari-Rajasthani and tactical looks. No third-party model is bundled.
- `AaravaliLocalization`: Hindi/English/Mewari-Bhili starter dictionary for menu, HUD, victory and key Mewar POIs. Review native Mewari/Bhili wording before release.
- `AaravaliAudioManager`: pooled one-shot SFX and forest ambience hooks; clips remain Inspector-assigned.
- `AaravaliObjectPoolRegistry`: bounded prefab pool for local VFX/projectile cosmetics. NGO NetworkObjects must still be spawned/despawned by the server, not this local pool.
- `AaravaliQualityPresets`: Lite 2GB, Balanced 3GB, High 4GB+ quality settings.
- `AaravaliFullLiteSetup`: requested single menu entry that invokes existing three-scene generation, installs runtime service roots and runs existing build preflight.

## Explicit release gaps (not claimed as complete)
This integration does not create production male/female FBX models, attire art, weapon animations, projectile arrow prefabs, spear/sword combat integration, vehicle/boat art/physics, full 60-player load testing, or final native-language localization. Existing default combat loadout includes rifle/SMG/sniper/bow, but the bow currently follows the combat system's existing hit-registration path; it is not represented here as a new replicated projectile. Existing vehicle controller provides generic network vehicles, not a finished boat-specific watercraft. Wildlife agent currently supports wander/flee behaviour; species-specific predator attack AI and crocodile aquatic habitat need additional authored tuning.

## Verification
GitHub source validation checks project structure, anti-cheat contracts, and brace balance. It is not Unity compilation. A Unity 6000.0.28f1 Editor import/compile, Android development APK build and Linux dedicated server build must still be run on a machine with Unity modules and valid licensing. No claim of zero Unity compiler errors is made until those jobs pass.

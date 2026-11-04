# Spreading Devastation config reference

File: `VintagestoryData/ModConfig/SpreadingDevastationConfig.json`. Written with defaults the first time the mod runs. Edit it with the server stopped, or use the `/devastate` commands where one exists.

Generated from the source comments by `tools/gen_config_doc.py`; do not edit by hand.

| Setting | Type | Default | What it does |
|---|---|---|---|
| `DebugLogging` | bool | `false` | Enable verbose diagnostic logging (default: false). When OFF, the mod's internal per-chunk / per-particle diagnostics are silent so they cannot fill the server log/debug folder over time. Turn ON only while troubleshooting, via /devastate debug on. Errors and important warnings are always logged regardless of this setting. |
| `SpeedMultiplier` | double | `1.0` | Global speed multiplier for all devastation spread (default: 1.0) |
| `MaxSpeedMultiplier` | double | `20.0` | Maximum effective speed multiplier for devastation spread (default: 20.0). Speed will never exceed this value even with storm boosts. |
| `MaxSources` | int | `20` | Maximum number of devastation sources (caps metastasis growth) (default: 20) |
| `MinYLevel` | int | `100` | Minimum Y level for new metastasis sources (default: 100) |
| `DefaultRange` | int | `8` | Default range for new devastation sources (default: 8) |
| `DefaultAmount` | int | `1` | Default amount of blocks to process per tick (default: 1) |
| `MetastasisThreshold` | int | `300` | Blocks to devastate before spawning metastasis (default: 300) |
| `SaturationThreshold` | double | `0.75` | Local saturation percentage to trigger metastasis spawn (default: 0.75) |
| `LowSuccessThreshold` | double | `0.2` | Low success rate threshold for expanding search radius (default: 0.2) |
| `VeryLowSuccessThreshold` | double | `0.05` | Very low success rate threshold for stalling detection (default: 0.05) |
| `RequireSourceAirContact` | bool | `true` | When enabled, new metastasis source positions must be adjacent to air. This keeps spreading along surfaces rather than through solid rock. Does NOT restrict which blocks can be devastated. (default: true) |
| `MetastasisRadiusVariation` | double | `0.5` | Variation in child source range as a fraction of parent range. Child range = parent range * (1 ± this value) E.g., 0.5 means 50-150% of parent range. (default: 0.5) |
| `ChildSpawnDelaySeconds` | double | `120.0` | Delay in seconds between spawning child sources (default: 120.0) Affected by speed multiplier. |
| `MaxFailedSpawnAttempts` | int | `10` | Number of failed spawn attempts before marking a source as saturated (default: 10) |
| `PillarSearchHeight` | int | `5` | Vertical search range (±blocks) when using pillar strategy for metastasis (default: 5) |
| `ShowSourceMarkers` | bool | `true` | Show magenta debug particles on devastation sources to visualize them (default: true) |
| `DiagonalSpreadingEnabled` | bool | `true` | When enabled, devastation spreads diagonally (26 directions) instead of only cardinal (6 directions). This helps catch isolated blocks like leaves that only touch diagonally. (default: true) |
| **Devastated Chunk Settings** | | | |
| `ChunkSpawnIntervalMinHours` | double | `0.5` | Minimum interval in game hours between enemy spawns in devastated chunks (default: 0.5) Actual spawn time is randomized between this and ChunkSpawnIntervalMaxHours. |
| `ChunkSpawnIntervalMaxHours` | double | `1.0` | Maximum interval in game hours between enemy spawns in devastated chunks (default: 1.0) Actual spawn time is randomized between ChunkSpawnIntervalMinHours and this. |
| `ChunkSpawnCooldownHours` | double | `4.0` | Cooldown in game hours after a spawn before the next spawn can occur (default: 4.0) This is a hard minimum regardless of the random interval. |
| `ChunkSpawnMinDistance` | int | `16` | Minimum distance in blocks from the nearest player for mob spawns (default: 16) |
| `ChunkSpawnMaxDistance` | int | `48` | Maximum distance in blocks from the nearest player for mob spawns (default: 48) |
| `ChunkSpawnMaxMobsPerChunk` | int | `3` | Maximum number of mobs that can be spawned in a single chunk (default: 3) Once this limit is reached, no more spawns will occur in that chunk. |
| **================= BASE GAME CORRUPT CREATURES =================** | | | |
| **================= RUST AND ROT MOD (rustandrot) =================** | | | |
| **================= PRIMITIVE SURVIVAL MOD =================** | | | |
| **================= WILDERLANDS RUSTBOUND MOD =================** | | | |
| `ChunkStabilityDrainRate` | double | `0.0001` | Temporal stability drain rate per 500ms tick when player is in devastated chunk (default: 0.0001) |
| `ChunkSpreadEnabled` | bool | `true` | Whether devastated chunks can spread to nearby chunks (default: true) |
| `ChunkSpreadChance` | double | `0.05` | Chance (0.0-1.0) for a devastated chunk to spread each check interval (default: 0.05 = 5%) |
| `ChunkSpreadIntervalSeconds` | double | `60.0` | Base interval in seconds between chunk spread checks (default: 60). Affected by SpeedMultiplier. |
| `ChunkMaxDepthBelowSurface` | int | `10` | Maximum depth below surface that chunk devastation can spread (default: 10). Only applies when RequireSourceAirContact is true. Set to -1 to disable depth limiting. |
| `ChunkEdgeBleedDepth` | int | `3` | Maximum number of blocks that devastation can "bleed" past chunk edges into non-devastated chunks (default: 3). This creates organic, uneven borders instead of straight lines along chunk boundaries. Set to 0 to disable edge bleeding. |
| `ChunkEdgeBleedChance` | double | `0.3` | Chance (0.0-1.0) for each edge block to bleed into the adjacent chunk (default: 0.3 = 30%). Lower values create more sparse, irregular borders. |
| **Rift Ward Settings** | | | |
| `RiftWardResyncOnJoin` | bool | `true` | Re-send nearby rift ward blocks to a player a few seconds after they join (default: true). Works around the base game sometimes showing a ward as invisible and inactive to a freshly logged-in player until they right-click it. |
| `RiftWardResyncOnReturn` | bool | `true` | Re-send a rift ward to players a few seconds after a player walks away from it and comes back (default: true). Works around the same base game bug as RiftWardResyncOnJoin. |
| `RiftWardProtectionRadius` | int | `128` | Protection radius in blocks for rift wards (default: 128). Rift wards prevent devastation from spreading within this radius. |
| `RiftWardHealingRate` | double | `10.0` | Base healing rate in blocks per second for rift wards (default: 10.0). This is multiplied by the rift ward speed multiplier. |
| `RiftWardSpeedMultiplier` | double | `-1` | Speed multiplier for rift ward healing (default: -1 = use global SpeedMultiplier). Set to a positive value to use a custom speed independent of global devastation speed. |
| `RiftWardHealingEnabled` | bool | `true` | Whether rift wards should actively heal devastated blocks (default: true). If false, rift wards only prevent new devastation. |
| `RiftWardScanIntervalSeconds` | double | `45.0` | Interval in seconds between rift ward state checks (default: 45.0). Staggered from weather updates (25s) to avoid simultaneous processing. |
| `RiftWardCleanMode` | string | `"raster"` | Rift ward cleaning mode: "raster", "radial", or "random" (default: "raster"). - raster: Deterministic sphere scan that processes every block exactly once (most efficient) - radial: Random sampling that expands outward from center (legacy mode) - random: Random sampling throughout the entire protection radius |
| `RiftWardRadialCleanEnabled` | bool | `true` | [DEPRECATED] Use RiftWardCleanMode instead. Kept for config compatibility. If RiftWardCleanMode is not set, this determines radial (true) vs random (false). |
| `RiftWardStabilityRestoreEnabled` | bool | `true` | Whether rift wards should restore temporal stability to players within their protection radius (default: true). Players in rift ward protected areas will gradually regain temporal stability. |
| `RiftWardStabilityRestoreRate` | double | `0.0005` | Temporal stability restore rate per 500ms tick when player is in rift ward protected area (default: 0.0005). This is approximately 0.1% per second, or about 10% per 100 seconds. |
| `RiftWardTemporalStormShrinkEnabled` | bool | `true` | Whether rift ward protection radius shrinks during temporal storms (default: true). When enabled, rift ward protection is weakened during storms. Mini rift wards shrink too. |
| `RiftWardTemporalStormShrinkFraction` | double | `0.2` | Fraction by which rift ward protection radius shrinks during temporal storms (default: 0.2 = 20%). A value of 0.2 means a 100 block radius becomes 80 blocks during storms. Range: 0.0 (no shrink) to 1.0 (complete loss of protection). |
| **Devastation Fog Effect Settings** | | | |
| `FogEffectEnabled` | bool | `true` | Whether to show fog/sky color effect in devastated chunks (default: true). |
| `FogColorR` | float | `0.55f` | Fog color R component (0.0-1.0). Default rusty orange: 0.55 |
| `FogColorG` | float | `0.25f` | Fog color G component (0.0-1.0). Default rusty orange: 0.25 |
| `FogColorB` | float | `0.15f` | Fog color B component (0.0-1.0). Default rusty orange: 0.15 |
| `FogDensity` | float | `0.025f` | Fog density in devastated areas (default: 0.025). Higher = thicker fog. The official Devastation location uses 0.05. |
| `FogMin` | float | `0.15f` | Minimum fog level in devastated areas (default: 0.15). Higher = more baseline fog. |
| `FogColorWeight` | float | `0.7f` | How strongly the fog color is applied (0.0-1.0, default: 0.7). |
| `FogDensityWeight` | float | `0.5f` | How strongly the fog density is applied (0.0-1.0, default: 0.5). |
| `FogMinWeight` | float | `0.6f` | How strongly the minimum fog is applied (0.0-1.0, default: 0.6). |
| `FogTransitionSpeed` | float | `0.5f` | How fast the fog effect transitions in/out in seconds (default: 0.5). |
| `FlatFogDensity` | float | `0.015f` | Flat fog density for horizon obscuring (default: 0.015). This creates a horizontal fog layer that obscures distant terrain and the horizon. Set to 0 to disable flat fog. |
| `FlatFogDensityWeight` | float | `0.8f` | How strongly the flat fog density is applied (0.0-1.0, default: 0.8). |
| `FlatFogYOffset` | float | `-50f` | Y offset for flat fog position relative to player (default: -50). Negative values place the fog layer below the player. |
| `FogEdgeIntensity` | float | `0.4f` | Fog intensity multiplier for edge chunks (chunks with non-devastated neighbors). Default: 0.4 (40% intensity at edges). Range 0.0-1.0. |
| `FogInteriorIntensity` | float | `1.2f` | Fog intensity multiplier for interior chunks (chunks fully surrounded by devastation). Default: 1.2 (120% intensity in interior). Can exceed 1.0 for extra intensity. |
| `FogDistanceFullIntensity` | float | `48f` | Distance in blocks over which fog transitions from edge to full intensity. At distance 0 from non-devastated area, fog is at edge intensity. At this distance or beyond, fog is at full intensity. Default: 48 blocks (1.5 chunks). |
| `FogApproachDistance` | float | `20f` | Distance in blocks outside devastated areas where fog effect begins. At this distance, fog starts appearing (0% intensity). As you get closer, fog increases until entering the devastated chunk. Default: 20 blocks. |
| `FogInterpolationSpeed` | float | `0.5f` | How fast the fog effect interpolates toward target intensity (per second). Higher values = faster response, lower values = smoother transitions. Default: 0.5 (takes ~2 seconds to fully transition). |
| **Animal Insanity Settings** | | | |
| `AnimalInsanityEnabled` | bool | `true` | Whether animals in devastated chunks become permanently hostile (default: true). Insane animals will attack players on sight and remain hostile even after leaving devastated areas. |
| `AnimalInsanityCheckIntervalSeconds` | double | `3.0` | Interval in seconds between animal insanity checks (default: 3.0). Lower values make animals go insane faster but use more CPU. |
| `AnimalInsanitySearchRadius` | int | `48` | Radius in blocks around each player to search for animals to drive insane (default: 48). Animals outside this radius won't be affected even if in devastated chunks. |
| `AnimalInsanityChance` | double | `0.3` | Chance (0.0-1.0) for an animal to go insane each check while in a devastated chunk (default: 0.3). Lower values create more gradual onset of insanity. |
| `AnimalInsanityEntityCodes` | string | `"wolf,bear,hyena,boar,pig,sheep,goat,chicken,hare,fox,raccoon,deer,gazelle,moose,aurochs"` | Comma-separated list of entity code prefixes for animals that can go insane (default: common animals). Use wildcards like "wolf*" to match variants. Set to "*" to affect all creatures. |
| `AnimalInsanityExcludeCodes` | string | `"drifter,locust,bell,bowtorn,eidolon,shiver"` | Comma-separated list of entity code prefixes to exclude from insanity (default: hostile mobs). These entities will never go insane (they're typically already hostile). |
| **Trader Removal Settings** | | | |
| `TraderRemovalEnabled` | bool | `true` | Whether traders in devastated areas should be killed (default: true). Traders (humanoid-trader-*) within devastated chunks will die. Since traders spawn with their carts during world generation, killing them and devastating their structures prevents respawning. |
| `BrokenGearsEnabled` | bool | `true` | Whether the game's broken gears appear on fully devastated land (default: true). Each fully devastated chunk gets one roll, ever. Gears are decoration only. Healing does not remove them, but a player can break them. |
| `BrokenGearChancePerChunk` | double | `0.08` | Chance that a fully devastated chunk gets one broken gear (default: 0.08 = about 1 chunk in 12). Set it to 1.0 for a while to see what the gears look like. |
| `TraderRemovalCheckIntervalSeconds` | double | `5.0` | Interval in seconds between trader removal checks (default: 5.0). Lower values remove traders faster but use slightly more CPU. |
| `TraderEntityCodes` | string | `"humanoid-trader"` | Comma-separated list of entity code patterns for traders to remove (default: humanoid-trader). Uses prefix matching - "humanoid-trader" matches all trader variants. |
| **Block Conversion Sound Settings** | | | |
| `EnableConversionSounds` | bool | `true` | Whether to play sounds when blocks are converted by devastation (default: true). |
| `ConversionSoundVolume` | float | `0.5f` | Volume of block conversion sounds (0.0-1.0, default: 0.5). |
| **Particle Effect Settings** | | | |
| `DevastationParticlesEnabled` | bool | `true` | Whether to show smoke particles when blocks are converted to devastated forms (default: true). |
| `HealingParticlesEnabled` | bool | `true` | Whether to show blue particles when blocks are healed/cleaned (default: true). |
| `ChunkBorderParticlesEnabled` | bool | `true` | Whether to show devastation particles at chunk borders where devastated chunks meet protected chunks (default: true). Creates a visible barrier effect at the edge of protected areas. |
| `DevastationParticleCount` | int | `5` | Number of particles to spawn per devastated block conversion (default: 5). |
| `HealingParticleCount` | int | `8` | Number of particles to spawn per healed block (default: 8). |
| `MaxChunkBorderParticlesPerTick` | int | `10` | Maximum number of chunk border blocks to emit particles from per tick (default: 10). Limits CPU usage for chunk border particle effects. |
| `ChunkBorderParticleIntervalSeconds` | double | `0.5` | Interval in seconds between chunk border particle emissions (default: 0.5). |
| `ParticlesRequireAirAbove` | bool | `true` | Whether particles only spawn on blocks exposed to air above (default: true). This significantly improves performance by not spawning particles underground. |
| `MaxParticlesPerSecond` | int | `50` | Maximum number of particles to spawn per second across all conversions (default: 50). When this limit is reached, only conversions near players will spawn particles. |
| `ParticlePlayerProximityChunks` | int | `3` | Distance in chunks within which particles will always spawn when particle limit is reached (default: 3). Blocks outside this distance from any player won't emit particles when at the particle limit. |
| `ParticleSizeMultiplier` | float | `1.0f` | Multiplier for particle size (default: 1.0). Higher values = larger particles. |
| `ParticleDensityMultiplier` | float | `1.0f` | Multiplier for particle density/quantity (default: 1.0). Higher values = more particles per conversion. |
| `ParticleLifetimeMultiplier` | float | `1.0f` | Multiplier for particle lifetime (default: 1.0). Higher values = particles last longer and fade more slowly. |
| `ParticleOpacity` | float | `1.0f` | Starting opacity for particles (0.0-1.0, default: 1.0). 1.0 = fully opaque at start, 0.5 = 50% transparent at start. Particles fade linearly from this opacity to fully transparent over their lifetime. |
| **Devastation Weather Settings** | | | |
| `WeatherEffectsEnabled` | bool | `true` | Whether to create ominous weather (storm clouds, thunder, lightning) above devastated regions (default: true). Weather intensity increases with devastation level in the region. |
| `WeatherUpdateIntervalSeconds` | double | `25.0` | Interval in seconds between weather updates (default: 25.0). Lower values respond faster to devastation changes but may cause more frequent weather transitions. Staggered from rift ward scans to avoid simultaneous processing. |
| `WeatherMinIntensity` | float | `0.15f` | Minimum devastation intensity (0.0-1.0) to trigger any weather effects (default: 0.15). Below this threshold, normal weather patterns continue. |
| `WeatherTier1Threshold` | float | `0.15f` | Devastation threshold for Tier 1 weather - dark storm clouds with light thunder (default: 0.15). |
| `WeatherTier2Threshold` | float | `0.30f` | Devastation threshold for Tier 2 weather - storm clouds with heavy thunder (default: 0.30). |
| `WeatherTier3Threshold` | float | `0.50f` | Devastation threshold for Tier 3 weather - heavy storms with thunder and lightning (default: 0.50). |
| `WeatherTier1Pattern` | string | `"cumulonimbus"` | Weather pattern code for Tier 1 (default: "cumulonimbus"). Dark storm clouds. Available patterns: clearsky, mediumhaze, stronghaze, cumulonimbus, cumulonimbusr, cumulonimbusrf |
| `WeatherTier2Pattern` | string | `"overcast"` | Weather pattern code for Tier 2 (default: "overcast"). Full cloud coverage. |
| `WeatherTier3Pattern` | string | `"overcastundulating"` | Weather pattern code for Tier 3 (default: "overcastundulating"). Overcast with undulating clouds. |
| `WeatherTier1Event` | string | `"lightthunder"` | Weather event code for Tier 1 (default: "lightthunder"). Available events: noevent, lightthunder, heavythunder, smallhail, largehail |
| `WeatherTier2Event` | string | `"heavythunder"` | Weather event code for Tier 2 (default: "heavythunder"). |
| `WeatherTier3Event` | string | `"heavythunder"` | Weather event code for Tier 3 (default: "heavythunder"). |
| `WeatherTier1Wind` | string | `"mediumbreeze"` | Wind pattern code for Tier 1 (default: "mediumbreeze"). Available patterns: still, lightbreeze, mediumbreeze, strongbreeze, storm |
| `WeatherTier2Wind` | string | `"strongbreeze"` | Wind pattern code for Tier 2 (default: "strongbreeze"). |
| `WeatherTier3Wind` | string | `"storm"` | Wind pattern code for Tier 3 (default: "storm"). |
| `WeatherInstantTransitions` | bool | `false` | Whether weather transitions should be instant (true) or gradual (false). Gradual transitions blend smoothly between weather patterns. (default: false) |
| `WeatherHysteresis` | float | `0.05f` | Hysteresis amount for weather tier thresholds (default: 0.05). Weather tier activates at threshold, but only deactivates at (threshold - hysteresis). This prevents flickering when intensity hovers near a threshold. |
| **Devastation Music Settings** | | | |
| `MusicEnabled` | bool | `true` | Whether to play eerie ambient music when in devastated chunks (default: true). Music fades in as you enter devastated areas and fades out when you leave. |
| `MusicVolume` | float | `0.5f` | Base volume for devastation ambient sounds (0.0-1.0, default: 0.5). The actual volume scales with fog intensity. |
| `MusicSoundFile` | string | `"effect/tempstab-verylow"` | Sound file path for devastation ambient sound (without .ogg extension). Use "effect/tempstab-verylow" for intense temporal storm sound (default). Use "effect/tempstab-low" for a less intense version. Use "effect/tempstab-drain" for the stability drain sound. For custom sounds, use just the filename and place in assets/spreadingdevastation/sounds/music/. A full domain:path also works. The game's Devastation music by Lophi is game:music/devastation-baselayer, game:music/devastation-bellsandrust, game:music/devastation-erelharrass and game:music/devastation-erelfight (the boss part). Music files follow the game's music volume slider, and the game's own music stays quiet while one plays. Separate several sounds with a vertical bar to cycle through them. |
| `MusicFadeInSpeed` | float | `0.3f` | How fast the music fades in per second (default: 0.3). Lower values = slower fade in. |
| `MusicFadeOutSpeed` | float | `0.5f` | How fast the music fades out per second (default: 0.5). Lower values = slower fade out. |
| `MusicIntensityThreshold` | float | `0.1f` | Minimum fog intensity (0.0-1.0) to trigger music playback (default: 0.1). Music won't play until fog reaches this intensity level. |
| `MusicLoop` | bool | `true` | Whether the music should loop continuously (default: true). |
| `AmbientSoundSuppression` | float | `0.8f` | How much to suppress normal ambient sounds when in devastated areas (0.0-1.0, default: 0.8). 1.0 = full suppression (silence other ambient sounds), 0.0 = no suppression. Note: This affects the volume of block ambient sounds like water, fire, etc. |
| `StabilityOverrideValue` | float | `0f` | Stability value returned in devastated chunks, controlling intensity of game's stability effects (0.0-1.0, default: 0.0). 0.0 = maximum instability effect (gear spins fast counter-clockwise, game plays loud stability sounds). Higher values reduce the effect intensity. 1.0 = no stability effect at all. Note: When MusicEnabled is false, stability effects are completely disabled regardless of this value. |
| **Initial Devastation Spawn Settings** | | | |
| `InitialSpawnDelayDays` | double | `-1.0` | Number of in-game days before initial devastation spawns at render distance edge (default: -1 = disabled). When set to a positive value (e.g., 5.0), devastation will automatically spawn at a player's render distance edge after that many in-game days have passed. This only happens once per world. Uses the game calendar (not real time). Set to -1 to disable automatic initial spawning. |
| `InitialSpawnMinDistanceFromSpawn` | int | `0` | The initial spawn only happens near a player who is at least this many blocks (horizontal) from the world's default spawn point (default: 0 = anywhere). Lets a server keep the starting area clean until people have spread out. Only used together with InitialSpawnDelayDays. |
| `InitialSpawnRequiredStoryFlag` | string | `""` | The initial spawn waits until any player has this story flag (default: empty = do not wait). Flags come from the game's dialogues. "gavelens" means a player brought the Lens from the Devastation location to Tobias. Other examples: "hasmettobias", "wallquestcompleted", "gerhardtquestcompleted", "agnieszkaquestcompleted". Only used together with InitialSpawnDelayDays. |
| `SpeedRampDays` | double | `0` | Ramp the spread speed up over this many in-game days (default: 0 = no ramp). The effective speed starts at SpeedRampStartFraction of normal and reaches full speed after this many days, counted from InitialSpawnDelayDays when that is set, otherwise from the start of the world. For a slow-burn playthrough try 60 days with a start fraction of 0.1. |
| `SpeedRampStartFraction` | double | `0.1` | Where the speed ramp starts, as a fraction of normal speed (default: 0.1). Only used when SpeedRampDays is above 0. |
| **Render Distance Edge Spawning Settings** | | | |
| `EdgeSpawningEnabled` | bool | `false` | Whether to spawn devastation at render distance edge when none visible for a period (default: false). When enabled, if no devastation is visible within render distance for EdgeSpawningDelayMinutes, a new devastated chunk will spawn at the edge of render distance, positioned toward the last known devastation. |
| `EdgeSpawningDelayMinutes` | double | `10.0` | Minutes without visible devastation before edge spawn triggers (default: 10.0). Uses real-world time, not in-game time. |
| `EdgeSpawningCheckIntervalSeconds` | double | `60.0` | How often to check for visible devastation in seconds (default: 60.0). Lower values detect devastation faster but use slightly more CPU. |
| **Temporal Storm Settings** | | | |
| `TemporalStormEffectsEnabled` | bool | `true` | Whether temporal storm effects on devastation are enabled (default: true). Master toggle for storm-related effects. When enabled, temporal storms can speed up devastation spread, and (if TemporalStormSpawnEnabled is also true) spawn new devastation around players. |
| `TemporalStormSpawnEnabled` | bool | `false` | Whether temporal storms spawn new devastated blocks around players (default: false). This is the disruptive "storm seeds devastation" behavior. The TemporalStormSpeedMultiplier boost to existing devastation still applies independently of this flag. Requires TemporalStormEffectsEnabled to also be true. |
| `TemporalStormSpeedMultiplier` | double | `5.0` | Speed multiplier for devastation spread during temporal storms (default: 5.0). This multiplies the base SpeedMultiplier during active storms. Set to 1.0 to disable speed boost during storms. |
| `TemporalStormSpawnRadius` | int | `64` | Radius in blocks around each player where new devastated blocks can spawn during storms (default: 64). Devastation spawns at random positions within this radius. Only used when TemporalStormSpawnEnabled is true. |
| `TemporalStormSpawnIntervalSeconds` | double | `20.0` | Interval in seconds between storm devastation spawns around players (default: 20.0). Lower values spawn more frequently during storms. |
| `TemporalStormCreatesChunks` | bool | `true` | Whether storm-spawned devastation creates new devastated chunks (default: true). When true, spawned blocks will mark their chunk as devastated. When false, only converts individual blocks without chunk-wide effects. |

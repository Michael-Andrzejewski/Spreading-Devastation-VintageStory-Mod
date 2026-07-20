using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace SpreadingDevastation
{
    // Command handlers - partial class for SpreadingDevastationModSystem
    public partial class SpreadingDevastationModSystem
    {
        #region Command Handlers

        /// <summary>
        /// Registers the devastate command tree under the provided command name (e.g., "devastate" and alias "dv").
        /// </summary>
        private void RegisterDevastateCommand(ICoreServerAPI api, string commandName)
        {
            api.ChatCommands.Create(commandName)
                .WithDescription("Manage devastation sources")
                .RequiresPrivilege(Privilege.controlserver)
                .BeginSubCommand("add")
                    .WithDescription("Add a devastation source at the block you're looking at")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWordRange("range", "range"),
                              api.ChatCommands.Parsers.OptionalInt("rangeValue"),
                              api.ChatCommands.Parsers.OptionalWordRange("amount", "amount"),
                              api.ChatCommands.Parsers.OptionalInt("amountValue"))
                    .HandleWith(args => HandleAddCommand(args, false))
                .EndSubCommand()
                .BeginSubCommand("heal")
                    .WithDescription("Add a healing source at the block you're looking at")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWordRange("range", "range"),
                              api.ChatCommands.Parsers.OptionalInt("rangeValue"),
                              api.ChatCommands.Parsers.OptionalWordRange("amount", "amount"),
                              api.ChatCommands.Parsers.OptionalInt("amountValue"))
                    .HandleWith(args => HandleAddCommand(args, true))
                .EndSubCommand()
                .BeginSubCommand("remove")
                    .WithDescription("Remove devastation sources")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("target"))
                    .HandleWith(HandleRemoveCommand)
                .EndSubCommand()
                .BeginSubCommand("list")
                    .WithDescription("List devastation sources")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("countOrSummary"))
                    .HandleWith(HandleListCommand)
                .EndSubCommand()
                .BeginSubCommand("maxsources")
                    .WithDescription("Set maximum number of sources")
                    .WithArgs(api.ChatCommands.Parsers.OptionalInt("count"))
                    .HandleWith(HandleMaxSourcesCommand)
                .EndSubCommand()
                .BeginSubCommand("maxattempts")
                    .WithDescription("Set max failed spawn attempts before saturation")
                    .WithArgs(api.ChatCommands.Parsers.OptionalInt("count"))
                    .HandleWith(HandleMaxAttemptsCommand)
                .EndSubCommand()
                .BeginSubCommand("aircontact")
                    .WithDescription("Toggle surface spreading (require air contact for new sources)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("onoff"))
                    .HandleWith(HandleAirContactCommand)
                .EndSubCommand()
                .BeginSubCommand("markers")
                    .WithDescription("Toggle magenta source markers for debugging")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("onoff"))
                    .HandleWith(HandleMarkersCommand)
                .EndSubCommand()
                .BeginSubCommand("debug")
                    .WithDescription("Toggle verbose diagnostic logging (off by default; only for troubleshooting)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("onoff"))
                    .HandleWith(HandleDebugCommand)
                .EndSubCommand()
                .BeginSubCommand("diagonal")
                    .WithDescription("Toggle diagonal spreading (26 directions vs 6 cardinal)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("onoff"))
                    .HandleWith(HandleDiagonalCommand)
                .EndSubCommand()
                .BeginSubCommand("miny")
                    .WithDescription("Set minimum Y level for new sources")
                    .WithArgs(api.ChatCommands.Parsers.OptionalInt("level"))
                    .HandleWith(HandleMinYCommand)
                .EndSubCommand()
                .BeginSubCommand("stop")
                    .WithDescription("Pause all devastation spreading")
                    .HandleWith(args => { isPaused = true; return TextCommandResult.Success("Devastation spreading STOPPED. Use '/devastate start' to resume."); })
                .EndSubCommand()
                .BeginSubCommand("start")
                    .WithDescription("Resume devastation spreading")
                    .HandleWith(args => {
                        if (machineDestroyed) return TextCommandResult.Error("The Great Machine's core has been destroyed, so devastation stays off. Use '/devastate machine restore' to bring it back.");
                        isPaused = false; return TextCommandResult.Success("Devastation spreading STARTED.");
                    })
                .EndSubCommand()
                .BeginSubCommand("machine")
                    .WithDescription("Great Machine info and admin controls (status, locate, restore)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"))
                    .HandleWith(HandleMachineCommand)
                .EndSubCommand()
                .BeginSubCommand("status")
                    .WithDescription("Show current devastation status")
                    .HandleWith(HandleStatusCommand)
                .EndSubCommand()
                .BeginSubCommand("speed")
                    .WithDescription("Set devastation spread speed multiplier")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("multiplier"))
                    .HandleWith(HandleSpeedCommand)
                .EndSubCommand()
                .BeginSubCommand("maxspeed")
                    .WithDescription("Set maximum devastation spread speed (cap)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("multiplier"))
                    .HandleWith(HandleMaxSpeedCommand)
                .EndSubCommand()
                .BeginSubCommand("chunk")
                    .WithDescription("Mark the chunk you're looking at as devastated, or configure chunk settings")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleChunkCommand)
                .EndSubCommand()
                .BeginSubCommand("riftward")
                    .WithDescription("Configure rift ward settings (speed, list, info)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleRiftWardCommand)
                .EndSubCommand()
                .BeginSubCommand("fog")
                    .WithDescription("Configure devastation fog and sky effect")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("setting"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleFogCommand)
                .EndSubCommand()
                .BeginSubCommand("reset")
                    .WithDescription("Reset all config values to defaults")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("confirm"))
                    .HandleWith(HandleResetCommand)
                .EndSubCommand()
                .BeginSubCommand("blockinfo")
                    .WithDescription("Show block code of the block you're looking at (for debugging)")
                    .HandleWith(HandleBlockInfoCommand)
                .EndSubCommand()
                .BeginSubCommand("insanity")
                    .WithDescription("Manage animal insanity in devastated chunks")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleInsanityCommand)
                .EndSubCommand()
                .BeginSubCommand("testsuite")
                    .WithDescription("Run automated tests on mod features")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("testname"))
                    .HandleWith(HandleTestSuiteCommand)
                .EndSubCommand()
                .BeginSubCommand("particle")
                    .WithDescription("Configure devastation particle effects")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("setting"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleParticleCommand)
                .EndSubCommand()
                .BeginSubCommand("weather")
                    .WithDescription("Configure devastation weather effects")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"),
                              api.ChatCommands.Parsers.OptionalAll("args"))
                    .HandleWith(HandleWeatherCommand)
                .EndSubCommand()
                .BeginSubCommand("music")
                    .WithDescription("Debug devastation ambient sounds (status, play, skip, stop, list)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"),
                              api.ChatCommands.Parsers.OptionalAll("args"))
                    .HandleWith(HandleMusicCommand)
                .EndSubCommand()
                .BeginSubCommand("sound")
                    .WithDescription("Configure block conversion sound effects")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("setting"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleSoundCommand)
                .EndSubCommand()
                .BeginSubCommand("storm")
                    .WithDescription("Configure temporal storm devastation effects")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("setting"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleStormCommand)
                .EndSubCommand()
                .BeginSubCommand("edge")
                    .WithDescription("Configure edge spawning (spawns devastation when none visible)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("setting"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleEdgeCommand)
                .EndSubCommand()
                .BeginSubCommand("initial")
                    .WithDescription("Configure initial devastation spawn (one-time, game calendar based)")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("setting"),
                              api.ChatCommands.Parsers.OptionalAll("value"))
                    .HandleWith(HandleInitialCommand)
                .EndSubCommand()
                .BeginSubCommand("spawnpool")
                    .WithDescription("Manage entity spawn pool for devastated chunks")
                    .WithArgs(api.ChatCommands.Parsers.OptionalWord("action"),
                              api.ChatCommands.Parsers.OptionalAll("args"))
                    .HandleWith(HandleSpawnPoolCommand)
                .EndSubCommand();
        }

        private TextCommandResult HandleBlockInfoCommand(TextCommandCallingArgs args)
        {
            var player = args.Caller.Player as IServerPlayer;
            if (player == null) return TextCommandResult.Error("Player not found");

            var blockSel = player.CurrentBlockSelection;
            if (blockSel == null) return TextCommandResult.Error("Not looking at a block");

            Block block = sapi.World.BlockAccessor.GetBlock(blockSel.Position);
            if (block == null) return TextCommandResult.Error("Block not found");

            string fullCode = block.Code.ToString();
            string path = block.Code.Path;
            string domain = block.Code.Domain;

            bool canDevastate = TryGetDevastatedForm(block, blockSel.Position, out string devForm, out string regenTo);

            var lines = new List<string>
            {
                "=== Block Info ===",
                $"Full code: {fullCode}",
                $"Domain: {domain}",
                $"Path: {path}",
                $"Block ID: {block.Id}",
                $"Can devastate: {canDevastate}",
            };

            if (canDevastate)
            {
                lines.Add($"Devastated form: {devForm}");
                lines.Add($"Regenerates to: {regenTo}");
            }

            return SendChatLines(args, lines, "Block info sent to chat");
        }

        private TextCommandResult HandleInsanityCommand(TextCommandCallingArgs args)
        {
            string action = args.Parsers[0].GetValue() as string ?? "";
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (action.ToLowerInvariant())
            {
                case "enable":
                case "on":
                    config.AnimalInsanityEnabled = true;
                    SaveConfig();
                    return TextCommandResult.Success("Animal insanity ENABLED - animals in devastated chunks will go hostile");

                case "disable":
                case "off":
                    config.AnimalInsanityEnabled = false;
                    SaveConfig();
                    return TextCommandResult.Success("Animal insanity DISABLED - animals will behave normally");

                case "clear":
                case "cure":
                    int cured = ClearAllInsanity();
                    return TextCommandResult.Success($"Cleared insanity from {cured} entities (Note: they may still be aggressive until they reset)");

                case "chance":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current insanity chance: {config.AnimalInsanityChance:P0}. Use '/dv insanity chance [0.0-1.0]' to set.");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double newChance))
                    {
                        config.AnimalInsanityChance = Math.Clamp(newChance, 0.0, 1.0);
                        SaveConfig();
                        return TextCommandResult.Success($"Insanity chance set to {config.AnimalInsanityChance:P0}");
                    }
                    return TextCommandResult.Error("Invalid number. Use a value between 0.0 and 1.0");

                case "interval":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current check interval: {config.AnimalInsanityCheckIntervalSeconds:F1}s. Use '/dv insanity interval [seconds]' to set.");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double newInterval))
                    {
                        config.AnimalInsanityCheckIntervalSeconds = Math.Clamp(newInterval, 0.5, 60.0);
                        SaveConfig();
                        return TextCommandResult.Success($"Insanity check interval set to {config.AnimalInsanityCheckIntervalSeconds:F1} seconds");
                    }
                    return TextCommandResult.Error("Invalid number. Use a value between 0.5 and 60.0");

                case "radius":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current search radius: {config.AnimalInsanitySearchRadius} blocks. Use '/dv insanity radius [blocks]' to set.");
                    }
                    if (int.TryParse(value, out int newRadius))
                    {
                        config.AnimalInsanitySearchRadius = Math.Clamp(newRadius, 8, 256);
                        SaveConfig();
                        return TextCommandResult.Success($"Insanity search radius set to {config.AnimalInsanitySearchRadius} blocks");
                    }
                    return TextCommandResult.Error("Invalid number for radius");

                case "include":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current include patterns: {config.AnimalInsanityEntityCodes}");
                    }
                    config.AnimalInsanityEntityCodes = value;
                    insanityIncludePatterns = null; // Clear cache to force re-parse
                    SaveConfig();
                    return TextCommandResult.Success($"Insanity include patterns set to: {value}");

                case "exclude":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current exclude patterns: {config.AnimalInsanityExcludeCodes}");
                    }
                    config.AnimalInsanityExcludeCodes = value;
                    insanityExcludePatterns = null; // Clear cache to force re-parse
                    SaveConfig();
                    return TextCommandResult.Success($"Insanity exclude patterns set to: {value}");

                case "":
                case "info":
                case "status":
                default:
                    var lines = new List<string>
                    {
                        "=== Animal Insanity Settings ===",
                        $"Enabled: {(config.AnimalInsanityEnabled ? "YES" : "NO")}",
                        $"Insane entities tracked: {insaneEntityIds.Count}",
                        $"Check interval: {config.AnimalInsanityCheckIntervalSeconds:F1}s",
                        $"Search radius: {config.AnimalInsanitySearchRadius} blocks",
                        $"Insanity chance: {config.AnimalInsanityChance:P0}",
                        "",
                        "Include patterns: " + config.AnimalInsanityEntityCodes,
                        "Exclude patterns: " + config.AnimalInsanityExcludeCodes,
                        "",
                        "Commands:",
                        "  /dv insanity [on|off] - Enable or disable",
                        "  /dv insanity clear - Cure all insane animals",
                        "  /dv insanity chance [0-1] - Set insanity chance",
                        "  /dv insanity interval [sec] - Set check interval",
                        "  /dv insanity radius [blocks] - Set search radius",
                        "  /dv insanity include [codes] - Set affected animals",
                        "  /dv insanity exclude [codes] - Set immune animals"
                    };
                    return SendChatLines(args, lines, "Insanity info sent to chat");
            }
        }

        private TextCommandResult HandleSpeedCommand(TextCommandCallingArgs args)
        {
            string rawArg = args.Parsers[0].GetValue() as string;

            if (string.IsNullOrWhiteSpace(rawArg))
            {
                return SendChatLines(args, new[]
                {
                    $"Current devastation speed: {config.SpeedMultiplier:F2}x",
                    "Usage: /dv speed [multiplier] (e.g., 0.5 for half speed, 5 for 5x speed)"
                }, "Speed info sent to chat (scrollable)");
            }

            if (!double.TryParse(rawArg, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedSpeed))
            {
                return TextCommandResult.Error("Invalid number. Usage: /dv speed [multiplier] (e.g., 0.5, 1, 5)");
            }

            double newSpeed = Math.Clamp(parsedSpeed, 0.01, 100.0);
            config.SpeedMultiplier = newSpeed;
            SaveConfig();
            return TextCommandResult.Success($"Devastation speed set to {config.SpeedMultiplier:F2}x");
        }

        private TextCommandResult HandleMaxSpeedCommand(TextCommandCallingArgs args)
        {
            string rawArg = args.Parsers[0].GetValue() as string;

            if (string.IsNullOrWhiteSpace(rawArg))
            {
                return SendChatLines(args, new[]
                {
                    $"Current max devastation speed: {config.MaxSpeedMultiplier:F2}x",
                    "Usage: /dv maxspeed [multiplier] (e.g., 20 to cap at 20x)"
                }, "Max speed info sent to chat (scrollable)");
            }

            if (!double.TryParse(rawArg, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedSpeed))
            {
                return TextCommandResult.Error("Invalid number. Usage: /dv maxspeed [multiplier] (e.g., 10, 20, 50)");
            }

            double newMaxSpeed = Math.Clamp(parsedSpeed, 0.1, 1000.0);
            config.MaxSpeedMultiplier = newMaxSpeed;
            SaveConfig();
            return TextCommandResult.Success($"Maximum devastation speed set to {config.MaxSpeedMultiplier:F2}x");
        }

        private TextCommandResult HandleRiftWardCommand(TextCommandCallingArgs args)
        {
            string action = args.Parsers[0].GetValue() as string ?? "";
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (action.ToLowerInvariant())
            {
                case "speed":
                    return HandleRiftWardSpeedCommand(value);

                case "list":
                    return HandleRiftWardListCommand(args);

                case "rate":
                    return HandleRiftWardRateCommand(value);

                case "mode":
                    return HandleRiftWardModeCommand(value);

                case "radius":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Rift ward protection radius: {config.RiftWardProtectionRadius} blocks. Use '/dv riftward radius [blocks]' to set.");
                    }
                    if (int.TryParse(value, out int newRadius))
                    {
                        config.RiftWardProtectionRadius = Math.Clamp(newRadius, 8, 1024);
                        SaveConfig();
                        RebuildProtectedChunkCache();
                        return TextCommandResult.Success($"Rift ward protection radius set to {config.RiftWardProtectionRadius} blocks");
                    }
                    return TextCommandResult.Error("Invalid number for radius");

                case "stormshrink":
                    return HandleRiftWardStormShrinkCommand(value);

                case "":
                case "info":
                case "status":
                    double effectiveSpeed = config.RiftWardSpeedMultiplier > 0 ? config.RiftWardSpeedMultiplier : config.SpeedMultiplier;
                    string speedSource = config.RiftWardSpeedMultiplier > 0 ? "custom" : "global";
                    string healingMode = GetEffectiveCleanMode();
                    bool stormActive = IsTemporalStormActive();
                    int currentRadius = GetRiftWardProtectionRadius();
                    string radiusInfo = stormActive && config.RiftWardTemporalStormShrinkEnabled
                        ? $"{config.RiftWardProtectionRadius} blocks (currently {currentRadius} during storm)"
                        : $"{config.RiftWardProtectionRadius} blocks";
                    string stormShrinkInfo = config.RiftWardTemporalStormShrinkEnabled
                        ? $"ON ({config.RiftWardTemporalStormShrinkFraction * 100:F0}% shrink)"
                        : "OFF";
                    return SendChatLines(args, new[]
                    {
                        "=== Rift Ward Settings ===",
                        $"Protection radius: {radiusInfo}",
                        $"Storm shrink: {stormShrinkInfo}",
                        $"Healing enabled: {config.RiftWardHealingEnabled}",
                        $"Healing mode: {healingMode} (raster=efficient scan, radial=outward, random=anywhere)",
                        $"Base healing rate: {config.RiftWardHealingRate:F1} blocks per sec",
                        $"Speed multiplier: {effectiveSpeed:F2}x ({speedSource})",
                        $"Effective rate: {config.RiftWardHealingRate * effectiveSpeed:F1} blocks per sec",
                        $"Active rift wards: {activeRiftWards?.Count ?? 0}",
                        "",
                        "Commands:",
                        "  /dv riftward radius [blocks] - Set protection radius",
                        "  /dv riftward stormshrink [on|off|fraction] - Storm shrink settings",
                        "  /dv riftward speed [multiplier] - Set healing speed (or 'global' to use /dv speed)",
                        "  /dv riftward rate [value] - Set base healing rate",
                        "  /dv riftward mode [raster|radial|random] - Set healing pattern mode",
                        "  /dv riftward list - Show all tracked rift wards"
                    }, "Rift ward info sent to chat");

                default:
                    return TextCommandResult.Error($"Unknown riftward action: {action}. Use: radius, stormshrink, speed, rate, mode, list, or info");
            }
        }

        private TextCommandResult HandleRiftWardSpeedCommand(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                double effectiveSpeed = config.RiftWardSpeedMultiplier > 0 ? config.RiftWardSpeedMultiplier : config.SpeedMultiplier;
                string speedSource = config.RiftWardSpeedMultiplier > 0 ? "custom" : "global";
                return TextCommandResult.Success($"Rift ward healing speed: {effectiveSpeed:F2}x ({speedSource}). Use '/dv riftward speed [multiplier]' to set, or 'global' to use devastation speed.");
            }

            if (value.ToLowerInvariant() == "global" || value.ToLowerInvariant() == "default")
            {
                config.RiftWardSpeedMultiplier = -1;
                SaveConfig();
                return TextCommandResult.Success($"Rift ward healing now uses global devastation speed ({config.SpeedMultiplier:F2}x)");
            }

            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedSpeed))
            {
                return TextCommandResult.Error("Invalid number. Usage: /dv riftward speed [multiplier] (e.g., 5, 10, or 'global')");
            }

            double newSpeed = Math.Clamp(parsedSpeed, 0.01, 1000.0);
            config.RiftWardSpeedMultiplier = newSpeed;
            SaveConfig();
            return TextCommandResult.Success($"Rift ward healing speed set to {config.RiftWardSpeedMultiplier:F2}x (effective rate: {config.RiftWardHealingRate * newSpeed:F1} blocks per sec)");
        }

        private TextCommandResult HandleRiftWardRateCommand(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return TextCommandResult.Success($"Rift ward base healing rate: {config.RiftWardHealingRate:F1} blocks per sec. Use '/dv riftward rate [value]' to set.");
            }

            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedRate))
            {
                return TextCommandResult.Error("Invalid number. Usage: /dv riftward rate [value] (e.g., 10, 50, 100)");
            }

            double newRate = Math.Clamp(parsedRate, 0.1, 10000.0);
            config.RiftWardHealingRate = newRate;
            SaveConfig();
            double effectiveSpeed = config.RiftWardSpeedMultiplier > 0 ? config.RiftWardSpeedMultiplier : config.SpeedMultiplier;
            return TextCommandResult.Success($"Rift ward base healing rate set to {config.RiftWardHealingRate:F1} blocks per sec (effective: {config.RiftWardHealingRate * effectiveSpeed:F1} blocks per sec)");
        }

        private TextCommandResult HandleRiftWardStormShrinkCommand(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                string status = config.RiftWardTemporalStormShrinkEnabled
                    ? $"ON ({config.RiftWardTemporalStormShrinkFraction * 100:F0}% shrink)"
                    : "OFF";
                bool stormActive = IsTemporalStormActive();
                string stormStatus = stormActive ? " (storm active)" : "";
                return TextCommandResult.Success($"Rift ward storm shrink: {status}{stormStatus}. Use '/dv riftward stormshrink [on|off|0.0-1.0]' to set.");
            }

            string valueLower = value.ToLowerInvariant();

            if (valueLower == "on" || valueLower == "enable" || valueLower == "true")
            {
                config.RiftWardTemporalStormShrinkEnabled = true;
                SaveConfig();
                RebuildProtectedChunkCache();
                return TextCommandResult.Success($"Rift ward storm shrink ENABLED. Protection shrinks by {config.RiftWardTemporalStormShrinkFraction * 100:F0}% during temporal storms.");
            }

            if (valueLower == "off" || valueLower == "disable" || valueLower == "false")
            {
                config.RiftWardTemporalStormShrinkEnabled = false;
                SaveConfig();
                RebuildProtectedChunkCache();
                return TextCommandResult.Success("Rift ward storm shrink DISABLED. Protection radius stays constant during storms.");
            }

            // Try to parse as a fraction (0.0 to 1.0)
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double fraction))
            {
                config.RiftWardTemporalStormShrinkFraction = Math.Clamp(fraction, 0.0, 1.0);
                config.RiftWardTemporalStormShrinkEnabled = true; // Enable when setting a value
                SaveConfig();
                RebuildProtectedChunkCache();
                int normalRadius = config.RiftWardProtectionRadius;
                int shrunkRadius = (int)(normalRadius * (1.0 - config.RiftWardTemporalStormShrinkFraction));
                return TextCommandResult.Success($"Rift ward storm shrink set to {config.RiftWardTemporalStormShrinkFraction * 100:F0}%. During storms: {normalRadius} blocks becomes {shrunkRadius} blocks.");
            }

            return TextCommandResult.Error("Invalid value. Usage: /dv riftward stormshrink [on|off|0.0-1.0]");
        }

        private TextCommandResult HandleRiftWardModeCommand(string value)
        {
            string currentMode = GetEffectiveCleanMode();

            if (string.IsNullOrWhiteSpace(value))
            {
                return TextCommandResult.Success($"Rift ward healing mode: {currentMode}. Use '/dv riftward mode [raster|radial|random]' to change.");
            }

            switch (value.ToLowerInvariant())
            {
                case "raster":
                case "scan":
                case "s":
                    config.RiftWardCleanMode = "raster";
                    SaveConfig();
                    // Reset all ward scan progress when switching to raster mode
                    foreach (var ward in activeRiftWards)
                    {
                        ward.CurrentCleanRadius = 0;
                        ward.ScanX = 0;
                        ward.ScanY = 0;
                        ward.ScanZ = 0;
                        ward.RasterScanComplete = false;
                    }
                    return TextCommandResult.Success("Rift ward healing mode set to raster. Expanding globe scan - efficient and thorough.");

                case "radial":
                case "r":
                    config.RiftWardCleanMode = "radial";
                    SaveConfig();
                    // Reset all ward clean progress when switching to radial mode
                    foreach (var ward in activeRiftWards)
                    {
                        ward.CurrentCleanRadius = 0;
                        ward.RadialCleanFailures = 0;
                    }
                    return TextCommandResult.Success("Rift ward healing mode set to radial. Devastation will be cleared outward from the center (legacy mode).");

                case "random":
                case "rand":
                    config.RiftWardCleanMode = "random";
                    SaveConfig();
                    return TextCommandResult.Success("Rift ward healing mode set to random. Devastation will be cleared randomly within protection radius.");

                default:
                    return TextCommandResult.Error($"Unknown mode: {value}. Use 'raster', 'radial', or 'random'.");
            }
        }

        private TextCommandResult HandleRiftWardListCommand(TextCommandCallingArgs args)
        {
            if (activeRiftWards == null || activeRiftWards.Count == 0)
            {
                return TextCommandResult.Success("No rift wards are currently tracked.");
            }

            string mode = GetEffectiveCleanMode();
            var lines = new List<string> { $"=== Tracked Rift Wards ({activeRiftWards.Count}) - Mode: {mode} ===" };
            foreach (var ward in activeRiftWards)
            {
                bool isActive = IsRiftWardActive(ward.Pos);
                string status = isActive ? "ACTIVE" : "inactive";
                string progressInfo = "";
                if (mode == "raster")
                {
                    string scanStatus = ward.RasterScanComplete ? "complete" : $"radius {ward.CurrentCleanRadius}/{config.RiftWardProtectionRadius}";
                    progressInfo = $", scan: {scanStatus}";
                }
                else if (mode == "radial")
                {
                    progressInfo = $", cleaned {ward.MaxCleanRadiusReached}/{config.RiftWardProtectionRadius}";
                }
                lines.Add($"  {ward.Pos} - {status}, healed {ward.BlocksHealed} blocks{progressInfo}");
            }
            return SendChatLines(args, lines, "Rift ward list sent to chat");
        }

        private TextCommandResult HandleParticleCommand(TextCommandCallingArgs args)
        {
            string setting = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (setting)
            {
                case "size":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Particle size multiplier: {config.ParticleSizeMultiplier:F2}x. Use '/dv particle size [multiplier]' (e.g., 1.5 for 50% larger)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float sizeMultiplier))
                    {
                        config.ParticleSizeMultiplier = Math.Clamp(sizeMultiplier, 0.1f, 10f);
                        SaveConfig();
                        return TextCommandResult.Success($"Particle size multiplier set to {config.ParticleSizeMultiplier:F2}x");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv particle size [multiplier] (0.1-10.0)");

                case "density":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Particle density multiplier: {config.ParticleDensityMultiplier:F2}x. Use '/dv particle density [multiplier]' (e.g., 2.0 for double particles)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float densityMultiplier))
                    {
                        config.ParticleDensityMultiplier = Math.Clamp(densityMultiplier, 0.1f, 10f);
                        SaveConfig();
                        return TextCommandResult.Success($"Particle density multiplier set to {config.ParticleDensityMultiplier:F2}x");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv particle density [multiplier] (0.1-10.0)");

                case "lifetime":
                case "life":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Particle lifetime multiplier: {config.ParticleLifetimeMultiplier:F2}x. Use '/dv particle lifetime [multiplier]' (e.g., 2.0 for particles that last twice as long)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float lifetimeMultiplier))
                    {
                        config.ParticleLifetimeMultiplier = Math.Clamp(lifetimeMultiplier, 0.1f, 10f);
                        SaveConfig();
                        return TextCommandResult.Success($"Particle lifetime multiplier set to {config.ParticleLifetimeMultiplier:F2}x");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv particle lifetime [multiplier] (0.1-10.0)");

                case "enabled":
                case "on":
                case "off":
                    if (setting == "on" || (setting == "enabled" && value.ToLowerInvariant() == "on"))
                    {
                        config.DevastationParticlesEnabled = true;
                        config.HealingParticlesEnabled = true;
                        SaveConfig();
                        return TextCommandResult.Success("All particles ENABLED");
                    }
                    else if (setting == "off" || (setting == "enabled" && value.ToLowerInvariant() == "off"))
                    {
                        config.DevastationParticlesEnabled = false;
                        config.HealingParticlesEnabled = false;
                        SaveConfig();
                        return TextCommandResult.Success("All particles DISABLED");
                    }
                    return TextCommandResult.Error("Usage: /dv particle [on|off]");

                case "limit":
                case "max":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Max particles per second: {config.MaxParticlesPerSecond}. Use '/dv particle limit [count]' to set.");
                    }
                    if (int.TryParse(value, out int maxParticles))
                    {
                        config.MaxParticlesPerSecond = Math.Clamp(maxParticles, 1, 1000000);
                        SaveConfig();
                        return TextCommandResult.Success($"Max particles per second set to {config.MaxParticlesPerSecond}");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv particle limit [count] (1-1000000)");

                case "proximity":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Particle proximity: {config.ParticlePlayerProximityChunks} chunks. Use '/dv particle proximity [chunks]' to set.");
                    }
                    if (int.TryParse(value, out int proximityChunks))
                    {
                        config.ParticlePlayerProximityChunks = Math.Clamp(proximityChunks, 1, 16);
                        SaveConfig();
                        return TextCommandResult.Success($"Particle proximity set to {config.ParticlePlayerProximityChunks} chunks");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv particle proximity [chunks] (1-16)");

                case "airabove":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        string airStatus = config.ParticlesRequireAirAbove ? "ON" : "OFF";
                        return TextCommandResult.Success($"Require air above: {airStatus}. Use '/dv particle airabove [on|off]' to toggle.");
                    }
                    if (value.Equals("on", StringComparison.OrdinalIgnoreCase) || value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase))
                    {
                        config.ParticlesRequireAirAbove = true;
                        SaveConfig();
                        return TextCommandResult.Success("Particles now require air above (underground particles disabled)");
                    }
                    else if (value.Equals("off", StringComparison.OrdinalIgnoreCase) || value == "0" || value.Equals("false", StringComparison.OrdinalIgnoreCase))
                    {
                        config.ParticlesRequireAirAbove = false;
                        SaveConfig();
                        return TextCommandResult.Success("Particles no longer require air above (underground particles enabled)");
                    }
                    return TextCommandResult.Error("Usage: /dv particle airabove [on|off]");

                case "opacity":
                case "alpha":
                case "transparency":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        float transparencyPercent = (1.0f - config.ParticleOpacity) * 100f;
                        return TextCommandResult.Success($"Particle opacity: {config.ParticleOpacity:F2} ({transparencyPercent:F0}% transparent at start). Use '/dv particle opacity [0.0-1.0]' to set.");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float opacity))
                    {
                        config.ParticleOpacity = Math.Clamp(opacity, 0.0f, 1.0f);
                        SaveConfig();
                        float newTransparencyPercent = (1.0f - config.ParticleOpacity) * 100f;
                        return TextCommandResult.Success($"Particle opacity set to {config.ParticleOpacity:F2} ({newTransparencyPercent:F0}% transparent at start)");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv particle opacity [0.0-1.0] (0.0 = invisible, 1.0 = fully opaque)");

                case "reset":
                case "defaults":
                    config.ParticleSizeMultiplier = 1.0f;
                    config.ParticleDensityMultiplier = 1.0f;
                    config.ParticleLifetimeMultiplier = 1.0f;
                    config.ParticleOpacity = 1.0f;
                    config.DevastationParticlesEnabled = true;
                    config.HealingParticlesEnabled = true;
                    config.MaxParticlesPerSecond = 50;
                    config.ParticlePlayerProximityChunks = 3;
                    config.ParticlesRequireAirAbove = true;
                    SaveConfig();
                    return TextCommandResult.Success("Particle settings reset to defaults");

                case "":
                case "info":
                case "status":
                default:
                    float infoTransparencyPercent = (1.0f - config.ParticleOpacity) * 100f;
                    return SendChatLines(args, new[]
                    {
                        "=== Particle Settings ===",
                        $"Devastation particles: {(config.DevastationParticlesEnabled ? "ON" : "OFF")}",
                        $"Healing particles: {(config.HealingParticlesEnabled ? "ON" : "OFF")}",
                        $"Size multiplier: {config.ParticleSizeMultiplier:F2}x",
                        $"Density multiplier: {config.ParticleDensityMultiplier:F2}x",
                        $"Lifetime multiplier: {config.ParticleLifetimeMultiplier:F2}x",
                        $"Opacity: {config.ParticleOpacity:F2} ({infoTransparencyPercent:F0}% transparent)",
                        $"Max per second: {config.MaxParticlesPerSecond}",
                        $"Proximity (when at limit): {config.ParticlePlayerProximityChunks} chunks",
                        $"Require air above: {(config.ParticlesRequireAirAbove ? "ON" : "OFF")}",
                        "",
                        "Commands:",
                        "  /dv particle [on|off] - Enable or disable all particles",
                        "  /dv particle size [multiplier] - Set particle size (0.1-10.0)",
                        "  /dv particle density [multiplier] - Set particle count (0.1-10.0)",
                        "  /dv particle lifetime [multiplier] - Set particle duration (0.1-10.0)",
                        "  /dv particle opacity [0.0-1.0] - Set starting opacity (fades to 0)",
                        "  /dv particle limit [count] - Set max particles per second",
                        "  /dv particle proximity [chunks] - Distance for priority spawning",
                        "  /dv particle airabove [on|off] - Toggle air-above requirement",
                        "  /dv particle reset - Reset all to defaults"
                    }, "Particle settings sent to chat");
            }
        }

        private TextCommandResult HandleWeatherCommand(TextCommandCallingArgs args)
        {
            string action = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (action)
            {
                case "enable":
                case "on":
                    config.WeatherEffectsEnabled = true;
                    SaveConfig();
                    return TextCommandResult.Success("Devastation weather effects ENABLED");

                case "disable":
                case "off":
                    config.WeatherEffectsEnabled = false;
                    activeWeatherRegions.Clear();
                    SaveConfig();
                    return TextCommandResult.Success("Devastation weather effects DISABLED");

                case "force":
                    {
                        var player = args.Caller.Player as IServerPlayer;
                        if (player == null) return TextCommandResult.Error("Player not found");

                        var blockSel = player.CurrentBlockSelection;
                        BlockPos pos = blockSel?.Position ?? player.Entity.Pos.AsBlockPos;

                        string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        string pattern = parts.Length > 0 ? parts[0] : "cumulonimbusrf";
                        string weatherEvent = parts.Length > 1 ? parts[1] : "heavythunder";

                        if (ForceWeatherInRegion(pos, pattern, weatherEvent))
                        {
                            return TextCommandResult.Success($"Forced weather: pattern={pattern}, event={weatherEvent}");
                        }
                        return TextCommandResult.Error("Failed to set weather. Region may not be loaded or pattern name is invalid.");
                    }

                case "clear":
                    {
                        int count = activeWeatherRegions.Count;
                        activeWeatherRegions.Clear();
                        return TextCommandResult.Success($"Cleared {count} active weather region(s). Weather will transition naturally.");
                    }

                case "tier1":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Tier 1 (threshold {config.WeatherTier1Threshold:F2}): pattern={config.WeatherTier1Pattern}, event={config.WeatherTier1Event}, wind={config.WeatherTier1Wind}");
                    }
                    {
                        string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 1) config.WeatherTier1Pattern = parts[0];
                        if (parts.Length >= 2) config.WeatherTier1Event = parts[1];
                        if (parts.Length >= 3) config.WeatherTier1Wind = parts[2];
                        SaveConfig();
                        return TextCommandResult.Success($"Weather Tier 1 set: pattern={config.WeatherTier1Pattern}, event={config.WeatherTier1Event}, wind={config.WeatherTier1Wind}");
                    }

                case "tier2":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Tier 2 (threshold {config.WeatherTier2Threshold:F2}): pattern={config.WeatherTier2Pattern}, event={config.WeatherTier2Event}, wind={config.WeatherTier2Wind}");
                    }
                    {
                        string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 1) config.WeatherTier2Pattern = parts[0];
                        if (parts.Length >= 2) config.WeatherTier2Event = parts[1];
                        if (parts.Length >= 3) config.WeatherTier2Wind = parts[2];
                        SaveConfig();
                        return TextCommandResult.Success($"Weather Tier 2 set: pattern={config.WeatherTier2Pattern}, event={config.WeatherTier2Event}, wind={config.WeatherTier2Wind}");
                    }

                case "tier3":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Tier 3 (threshold {config.WeatherTier3Threshold:F2}): pattern={config.WeatherTier3Pattern}, event={config.WeatherTier3Event}, wind={config.WeatherTier3Wind}");
                    }
                    {
                        string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 1) config.WeatherTier3Pattern = parts[0];
                        if (parts.Length >= 2) config.WeatherTier3Event = parts[1];
                        if (parts.Length >= 3) config.WeatherTier3Wind = parts[2];
                        SaveConfig();
                        return TextCommandResult.Success($"Weather Tier 3 set: pattern={config.WeatherTier3Pattern}, event={config.WeatherTier3Event}, wind={config.WeatherTier3Wind}");
                    }

                case "interval":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Weather update interval: {config.WeatherUpdateIntervalSeconds:F1} seconds");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double interval))
                    {
                        config.WeatherUpdateIntervalSeconds = Math.Clamp(interval, 5.0, 300.0);
                        SaveConfig();
                        return TextCommandResult.Success($"Weather update interval set to {config.WeatherUpdateIntervalSeconds:F1} seconds");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv weather interval [seconds] (5-300)");

                case "":
                case "status":
                case "info":
                default:
                    var lines = new List<string>
                    {
                        "=== Devastation Weather ===",
                        $"Weather effects: {(config.WeatherEffectsEnabled ? "ON" : "OFF")}",
                        $"Update interval: {config.WeatherUpdateIntervalSeconds:F1} seconds",
                        $"Min intensity: {config.WeatherMinIntensity:F2}",
                        $"Active regions: {GetActiveWeatherRegionCount()}",
                        "",
                        "Weather Tiers:",
                        $"  Tier 1 ({config.WeatherTier1Threshold:F2}+): {config.WeatherTier1Pattern} + {config.WeatherTier1Event} + {config.WeatherTier1Wind}",
                        $"  Tier 2 ({config.WeatherTier2Threshold:F2}+): {config.WeatherTier2Pattern} + {config.WeatherTier2Event} + {config.WeatherTier2Wind}",
                        $"  Tier 3 ({config.WeatherTier3Threshold:F2}+): {config.WeatherTier3Pattern} + {config.WeatherTier3Event} + {config.WeatherTier3Wind}",
                    };

                    // Add active region details if any
                    var activeRegions = GetActiveWeatherRegions().ToList();
                    if (activeRegions.Count > 0)
                    {
                        lines.Add("");
                        lines.Add("Active Regions:");
                        foreach (var region in activeRegions.Take(5))
                        {
                            string eventStr = string.IsNullOrEmpty(region.weatherEvent) ? "none" : region.weatherEvent;
                            string windStr = string.IsNullOrEmpty(region.windPattern) ? "none" : region.windPattern;
                            lines.Add($"  Region {region.regionKey}: {region.pattern} + {eventStr} + {windStr} (intensity: {region.intensity:F2})");
                        }
                        if (activeRegions.Count > 5)
                        {
                            lines.Add($"  ... and {activeRegions.Count - 5} more");
                        }
                    }

                    lines.Add("");
                    lines.Add("Commands:");
                    lines.Add("  /dv weather [on|off] - Enable or disable weather effects");
                    lines.Add("  /dv weather force [pattern] [event] - Force weather in current region");
                    lines.Add("  /dv weather clear - Clear all weather overrides");
                    lines.Add("  /dv weather tier1 [pattern] - Set Tier 1 pattern");
                    lines.Add("  /dv weather tier2 [pattern] [event] - Set Tier 2");
                    lines.Add("  /dv weather tier3 [pattern] [event] - Set Tier 3");
                    lines.Add("  /dv weather interval [seconds] - Set update interval");

                    return SendChatLines(args, lines, "Weather settings sent to chat");
            }
        }

        private TextCommandResult HandleMusicCommand(TextCommandCallingArgs args)
        {
            string action = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            // Get the player to send network packets to
            IServerPlayer player = args.Caller.Player as IServerPlayer;

            switch (action)
            {
                case "enable":
                case "on":
                    config.MusicEnabled = true;
                    SaveConfig();
                    BroadcastMusicConfig();
                    // Also send resume command to immediately start sounds if in devastated area
                    if (player != null)
                    {
                        serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "resume" }, player);
                    }
                    return TextCommandResult.Success("Devastation ambient sounds ENABLED");

                case "disable":
                case "off":
                    config.MusicEnabled = false;
                    SaveConfig();
                    BroadcastMusicConfig();
                    // Also send stop command to immediately silence any playing sounds
                    if (player != null)
                    {
                        serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "stop" }, player);
                    }
                    return TextCommandResult.Success("Devastation ambient sounds DISABLED");

                case "volume":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current volume: {config.MusicVolume:F2}");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float vol))
                    {
                        config.MusicVolume = Math.Clamp(vol, 0f, 1f);
                        SaveConfig();
                        BroadcastMusicConfig();
                        return TextCommandResult.Success($"Volume set to {config.MusicVolume:F2}");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv music volume [0.0-1.0]");

                case "stability":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Stability override value: {config.StabilityOverrideValue:F2} (0=max effect, 1=no effect)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float stabVal))
                    {
                        config.StabilityOverrideValue = Math.Clamp(stabVal, 0f, 1f);
                        SaveConfig();
                        BroadcastMusicConfig();
                        return TextCommandResult.Success($"Stability override set to {config.StabilityOverrideValue:F2} (0=max effect, 1=no effect)");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv music stability [0.0-1.0]");

                case "play":
                    if (player == null)
                    {
                        return TextCommandResult.Error("This command must be run by a player");
                    }
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Error("Usage: /dv music play [soundfile] - e.g., effect/tempstab-low");
                    }
                    serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "play", Argument = value.Trim() }, player);
                    return TextCommandResult.Success($"Force playing: {value.Trim()}");

                case "stop":
                    if (player == null)
                    {
                        return TextCommandResult.Error("This command must be run by a player");
                    }
                    serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "stop" }, player);
                    return TextCommandResult.Success("Stopped music playback");

                case "skip":
                case "next":
                    if (player == null)
                    {
                        return TextCommandResult.Error("This command must be run by a player");
                    }
                    serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "skip" }, player);
                    return TextCommandResult.Success("Skipped to next sound or silence");

                case "silence":
                    if (player == null)
                    {
                        return TextCommandResult.Error("This command must be run by a player");
                    }
                    float duration = 30f;
                    if (!string.IsNullOrWhiteSpace(value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float dur))
                    {
                        duration = dur;
                    }
                    serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "silence", Argument = duration.ToString(CultureInfo.InvariantCulture) }, player);
                    return TextCommandResult.Success($"Entering silence for {duration:F0} seconds");

                case "resume":
                    if (player == null)
                    {
                        return TextCommandResult.Error("This command must be run by a player");
                    }
                    serverNetworkChannel.SendPacket(new MusicCommandPacket { Command = "resume" }, player);
                    return TextCommandResult.Success("Resumed normal sound cycling");

                case "list":
                    return SendChatLines(args, new List<string>
                    {
                        "=== Default Sounds ===",
                        "  1. effect/tempstab-verylow (very low stability drone)",
                        "  2. effect/tempstab-low (low stability drone)",
                        "  3. effect/tempstab-drain (stability drain sound)"
                    }, "Sound list sent to chat");

                case "":
                case "status":
                case "info":
                default:
                    var statusLines = new List<string>
                    {
                        "=== Devastation Ambient Sounds ===",
                        $"Enabled: {(config.MusicEnabled ? "ON" : "OFF")}",
                        $"Volume: {config.MusicVolume:F2}",
                        $"Stability effect: {config.StabilityOverrideValue:F2} (0=max, 1=none)",
                        $"Fade in speed: {config.MusicFadeInSpeed:F2} (per sec)",
                        $"Fade out speed: {config.MusicFadeOutSpeed:F2} (per sec)",
                        $"Intensity threshold: {config.MusicIntensityThreshold:F2}",
                    };

                    statusLines.Add("");
                    statusLines.Add("Commands:");
                    statusLines.Add("  /dv music [on|off] - Enable or disable all audio");
                    statusLines.Add("  /dv music volume [0.0-1.0] - Set ambient music volume");
                    statusLines.Add("  /dv music stability [0.0-1.0] - Set stability effect (0=max, 1=none)");
                    statusLines.Add("  /dv music status - Show current state");
                    statusLines.Add("  /dv music list - List available sounds");
                    statusLines.Add("  /dv music play [sound] - Force play a sound");
                    statusLines.Add("  /dv music skip - Skip to next sound");
                    statusLines.Add("  /dv music silence [seconds] - Force silence");
                    statusLines.Add("  /dv music stop - Stop playback");
                    statusLines.Add("  /dv music resume - Resume normal cycling");

                    return SendChatLines(args, statusLines, "Music settings sent to chat");
            }
        }

        private TextCommandResult HandleSoundCommand(TextCommandCallingArgs args)
        {
            string setting = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (setting)
            {
                case "enable":
                case "on":
                    config.EnableConversionSounds = true;
                    SaveConfig();
                    return TextCommandResult.Success("Block conversion sounds ENABLED");

                case "disable":
                case "off":
                    config.EnableConversionSounds = false;
                    SaveConfig();
                    return TextCommandResult.Success("Block conversion sounds DISABLED");

                case "volume":
                case "vol":
                    if (string.IsNullOrEmpty(value))
                    {
                        return TextCommandResult.Success($"Current volume: {config.ConversionSoundVolume:F2} (0.0-1.0)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float vol))
                    {
                        config.ConversionSoundVolume = Math.Clamp(vol, 0f, 1f);
                        SaveConfig();
                        return TextCommandResult.Success($"Conversion sound volume set to {config.ConversionSoundVolume:F2}");
                    }
                    return TextCommandResult.Error("Invalid volume value (must be 0.0-1.0)");

                case "":
                default:
                    var statusLines = new List<string>
                    {
                        "=== Sound Settings ===",
                        $"Enabled: {config.EnableConversionSounds}",
                        $"Volume: {config.ConversionSoundVolume:F2}",
                        "",
                        "Usage:",
                        "  /dv sound [on|off] - Enable or disable sounds",
                        "  /dv sound volume [0.0-1.0] - Set volume"
                    };
                    return SendChatLines(args, statusLines, "Sound settings sent to chat");
            }
        }

        private TextCommandResult HandleStormCommand(TextCommandCallingArgs args)
        {
            string setting = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (setting)
            {
                case "enable":
                case "on":
                    config.TemporalStormEffectsEnabled = true;
                    SaveConfig();
                    return TextCommandResult.Success("Temporal storm devastation effects ENABLED");

                case "disable":
                case "off":
                    config.TemporalStormEffectsEnabled = false;
                    SaveConfig();
                    return TextCommandResult.Success("Temporal storm devastation effects DISABLED");

                case "spawn":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Storm spawns devastation around players: {(config.TemporalStormSpawnEnabled ? "ON" : "OFF")}");
                    }
                    if (value.ToLowerInvariant() == "on" || value.ToLowerInvariant() == "true")
                    {
                        config.TemporalStormSpawnEnabled = true;
                        SaveConfig();
                        return TextCommandResult.Success("Temporal storms will now spawn devastation around players (speed boost still applies regardless).");
                    }
                    else if (value.ToLowerInvariant() == "off" || value.ToLowerInvariant() == "false")
                    {
                        config.TemporalStormSpawnEnabled = false;
                        SaveConfig();
                        return TextCommandResult.Success("Temporal storms will no longer spawn devastation around players. The speed boost during storms still applies.");
                    }
                    return TextCommandResult.Error("Usage: /dv storm spawn [on|off]");

                case "speed":
                case "multiplier":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current storm speed multiplier: {config.TemporalStormSpeedMultiplier:F1}x");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double speedMult))
                    {
                        config.TemporalStormSpeedMultiplier = Math.Clamp(speedMult, 0.1, 100.0);
                        SaveConfig();
                        return TextCommandResult.Success($"Storm speed multiplier set to {config.TemporalStormSpeedMultiplier:F1}x");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv storm speed [multiplier]");

                case "radius":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current storm spawn radius: {config.TemporalStormSpawnRadius} blocks");
                    }
                    if (int.TryParse(value, out int radius))
                    {
                        config.TemporalStormSpawnRadius = Math.Clamp(radius, 16, 256);
                        SaveConfig();
                        return TextCommandResult.Success($"Storm spawn radius set to {config.TemporalStormSpawnRadius} blocks");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv storm radius [blocks]");

                case "interval":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current storm spawn interval: {config.TemporalStormSpawnIntervalSeconds:F1} seconds");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double interval))
                    {
                        config.TemporalStormSpawnIntervalSeconds = Math.Clamp(interval, 1.0, 300.0);
                        SaveConfig();
                        return TextCommandResult.Success($"Storm spawn interval set to {config.TemporalStormSpawnIntervalSeconds:F1} seconds");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv storm interval [seconds]");

                case "chunks":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Storm creates chunks: {(config.TemporalStormCreatesChunks ? "ON" : "OFF")}");
                    }
                    if (value.ToLowerInvariant() == "on" || value.ToLowerInvariant() == "true")
                    {
                        config.TemporalStormCreatesChunks = true;
                        SaveConfig();
                        return TextCommandResult.Success("Storm-spawned devastation will now create devastated chunks");
                    }
                    else if (value.ToLowerInvariant() == "off" || value.ToLowerInvariant() == "false")
                    {
                        config.TemporalStormCreatesChunks = false;
                        SaveConfig();
                        return TextCommandResult.Success("Storm-spawned devastation will only convert individual blocks");
                    }
                    return TextCommandResult.Error("Usage: /dv storm chunks [on|off]");

                case "":
                case "status":
                case "info":
                default:
                    bool stormActive = IsTemporalStormActive();
                    double effectiveSpeed = GetEffectiveSpeedMultiplier();

                    var lines = new List<string>
                    {
                        "=== Temporal Storm Devastation ===",
                        $"Enabled (master): {(config.TemporalStormEffectsEnabled ? "ON" : "OFF")}",
                        $"Spawn around players: {(config.TemporalStormSpawnEnabled ? "ON" : "OFF")}",
                        $"Storm active: {(stormActive ? "YES" : "NO")}",
                        $"Speed multiplier: {config.TemporalStormSpeedMultiplier:F1}x" + (stormActive ? $" (current effective: {effectiveSpeed:F1}x)" : ""),
                        $"Spawn radius: {config.TemporalStormSpawnRadius} blocks",
                        $"Spawn interval: {config.TemporalStormSpawnIntervalSeconds:F1} seconds",
                        $"Creates chunks: {(config.TemporalStormCreatesChunks ? "ON" : "OFF")}",
                        "",
                        "Commands:",
                        "  /dv storm [on|off] - Enable or disable storm effects (master)",
                        "  /dv storm spawn [on|off] - Whether storms spawn devastation around players",
                        "  /dv storm speed [multiplier] - Set speed boost during storms",
                        "  /dv storm radius [blocks] - Set spawn radius around players",
                        "  /dv storm interval [seconds] - Set spawn interval",
                        "  /dv storm chunks [on|off] - Whether spawns create devastated chunks"
                    };
                    return SendChatLines(args, lines, "Storm settings sent to chat");
            }
        }

        private TextCommandResult HandleEdgeCommand(TextCommandCallingArgs args)
        {
            string setting = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (setting)
            {
                case "enable":
                case "on":
                    config.EdgeSpawningEnabled = true;
                    SaveConfig();
                    return TextCommandResult.Success("Edge spawning ENABLED - devastation will spawn at render distance when none visible");

                case "disable":
                case "off":
                    config.EdgeSpawningEnabled = false;
                    SaveConfig();
                    return TextCommandResult.Success("Edge spawning DISABLED");

                case "delay":
                case "minutes":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current edge spawn delay: {config.EdgeSpawningDelayMinutes:F1} minutes");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double delayMin))
                    {
                        config.EdgeSpawningDelayMinutes = Math.Max(delayMin, 0.5);
                        SaveConfig();
                        return TextCommandResult.Success($"Edge spawn delay set to {config.EdgeSpawningDelayMinutes:F1} minutes");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv edge delay [minutes]");

                case "interval":
                case "check":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Current edge check interval: {config.EdgeSpawningCheckIntervalSeconds:F1} seconds");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double intervalSec))
                    {
                        config.EdgeSpawningCheckIntervalSeconds = Math.Clamp(intervalSec, 10.0, 300.0);
                        SaveConfig();
                        return TextCommandResult.Success($"Edge check interval set to {config.EdgeSpawningCheckIntervalSeconds:F1} seconds");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv edge interval [seconds]");

                case "":
                case "status":
                case "info":
                default:
                    var lines = new List<string>
                    {
                        "=== Edge Spawning ===",
                        $"Enabled: {(config.EdgeSpawningEnabled ? "ON" : "OFF")}",
                        $"Delay: {config.EdgeSpawningDelayMinutes:F1} minutes (time without visible devastation before spawn)",
                        $"Check interval: {config.EdgeSpawningCheckIntervalSeconds:F1} seconds",
                        "",
                        "Commands:",
                        "  /dv edge [on|off] - Enable or disable edge spawning",
                        "  /dv edge delay [minutes] - Set delay before spawning",
                        "  /dv edge interval [seconds] - Set check interval"
                    };
                    return SendChatLines(args, lines, "Edge spawning settings sent to chat");
            }
        }

        private TextCommandResult HandleInitialCommand(TextCommandCallingArgs args)
        {
            string setting = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (setting)
            {
                case "enable":
                case "on":
                    // Enable with default 5 days if currently disabled
                    if (config.InitialSpawnDelayDays < 0)
                    {
                        config.InitialSpawnDelayDays = 5.0;
                    }
                    SaveConfig();
                    return TextCommandResult.Success($"Initial spawn ENABLED - devastation will spawn after {config.InitialSpawnDelayDays:F1} in-game days");

                case "disable":
                case "off":
                    config.InitialSpawnDelayDays = -1.0;
                    SaveConfig();
                    return TextCommandResult.Success("Initial spawn DISABLED - no automatic spawning will occur");

                case "delay":
                case "days":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        if (config.InitialSpawnDelayDays < 0)
                        {
                            return TextCommandResult.Success("Initial spawn delay: DISABLED (set to -1)");
                        }
                        return TextCommandResult.Success($"Current initial spawn delay: {config.InitialSpawnDelayDays:F1} in-game days");
                    }
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double delayDays))
                    {
                        if (delayDays < 0)
                        {
                            config.InitialSpawnDelayDays = -1.0;
                            SaveConfig();
                            return TextCommandResult.Success("Initial spawn DISABLED (delay set to -1)");
                        }
                        config.InitialSpawnDelayDays = delayDays;
                        SaveConfig();
                        return TextCommandResult.Success($"Initial spawn delay set to {config.InitialSpawnDelayDays:F1} in-game days");
                    }
                    return TextCommandResult.Error("Invalid number. Usage: /dv initial delay [days] (use -1 to disable)");

                case "reset":
                    // Reset the completed flag to allow the spawn to happen again
                    initialSpawnCompleted = false;
                    return TextCommandResult.Success("Initial spawn reset - the spawn will occur again when the time is reached");

                case "trigger":
                case "spawn":
                    // Manually trigger the initial spawn immediately
                    if (initialSpawnCompleted)
                    {
                        return TextCommandResult.Error("Initial spawn has already occurred. Use '/dv initial reset' first to allow re-triggering.");
                    }

                    var allPlayers = sapi.World.AllOnlinePlayers;
                    if (allPlayers == null || allPlayers.Length == 0)
                    {
                        return TextCommandResult.Error("No players online to spawn devastation near");
                    }

                    // Use the calling player if they're in-game, otherwise pick random
                    IServerPlayer targetPlayer = args.Caller.Player as IServerPlayer;
                    if (targetPlayer?.Entity == null)
                    {
                        targetPlayer = allPlayers[sapi.World.Rand.Next(allPlayers.Length)] as IServerPlayer;
                    }
                    if (targetPlayer?.Entity == null)
                    {
                        return TextCommandResult.Error("Could not find a valid player to spawn devastation near");
                    }

                    int playerChunkX = (int)targetPlayer.Entity.Pos.X / CHUNK_SIZE;
                    int playerChunkZ = (int)targetPlayer.Entity.Pos.Z / CHUNK_SIZE;

                    if (TrySpawnEdgeDevastation(targetPlayer, playerChunkX, playerChunkZ))
                    {
                        initialSpawnCompleted = true;
                        return TextCommandResult.Success($"Initial devastation manually spawned at render distance edge (near {targetPlayer.PlayerName})");
                    }
                    return TextCommandResult.Error("Failed to spawn devastation - no valid location found at render distance edge");

                case "":
                case "status":
                case "info":
                default:
                    double currentDays = sapi.World.Calendar.TotalDays;
                    string statusText;
                    if (config.InitialSpawnDelayDays < 0)
                    {
                        statusText = "DISABLED";
                    }
                    else if (initialSpawnCompleted)
                    {
                        statusText = "COMPLETED";
                    }
                    else if (currentDays >= config.InitialSpawnDelayDays)
                    {
                        statusText = "PENDING (waiting for valid spawn location)";
                    }
                    else
                    {
                        double daysRemaining = config.InitialSpawnDelayDays - currentDays;
                        statusText = $"WAITING ({daysRemaining:F1} days remaining)";
                    }

                    var lines = new List<string>
                    {
                        "=== Initial Spawn (Game Calendar) ===",
                        $"Status: {statusText}",
                        $"Delay: {(config.InitialSpawnDelayDays < 0 ? "Disabled" : $"{config.InitialSpawnDelayDays:F1} in-game days")}",
                        $"Current game time: {currentDays:F1} days",
                        $"Completed: {(initialSpawnCompleted ? "Yes" : "No")}",
                        "",
                        "Commands:",
                        "  /dv initial [on|off] - Enable or disable initial spawn",
                        "  /dv initial delay [days] - Set delay in in-game days (-1 to disable)",
                        "  /dv initial reset - Reset completed flag to allow re-spawn",
                        "  /dv initial trigger - Manually trigger the spawn now"
                    };
                    return SendChatLines(args, lines, "Initial spawn settings sent to chat");
            }
        }

        private TextCommandResult HandleFogCommand(TextCommandCallingArgs args)
        {
            string setting = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();
            string value = args.Parsers[1].GetValue() as string ?? "";

            switch (setting)
            {
                case "enabled":
                case "on":
                case "off":
                    if (setting == "on" || (setting == "enabled" && value.ToLowerInvariant() == "on"))
                    {
                        config.FogEffectEnabled = true;
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success("Devastation fog effect ENABLED");
                    }
                    else if (setting == "off" || (setting == "enabled" && value.ToLowerInvariant() == "off"))
                    {
                        config.FogEffectEnabled = false;
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success("Devastation fog effect DISABLED");
                    }
                    return TextCommandResult.Error("Usage: /dv fog enabled [on|off]");

                case "color":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog color: R={config.FogColorR:F2} G={config.FogColorG:F2} B={config.FogColorB:F2}. Use '/dv fog color [r] [g] [b]' (0.0-1.0)");
                    }
                    // Parse r g b from value (space-separated)
                    var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3 &&
                        float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float r) &&
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float g) &&
                        float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float b))
                    {
                        config.FogColorR = Math.Clamp(r, 0f, 1f);
                        config.FogColorG = Math.Clamp(g, 0f, 1f);
                        config.FogColorB = Math.Clamp(b, 0f, 1f);
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success($"Fog color set to R={config.FogColorR:F2} G={config.FogColorG:F2} B={config.FogColorB:F2}");
                    }
                    return TextCommandResult.Error("Usage: /dv fog color [r] [g] [b] (values 0.0-1.0, e.g., '0.55 0.25 0.15')");

                case "density":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog density: {config.FogDensity:F4}. Use '/dv fog density [value]' (e.g., 0.004)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float density))
                    {
                        config.FogDensity = Math.Clamp(density, 0f, 1f);
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success($"Fog density set to {config.FogDensity:F4}");
                    }
                    return TextCommandResult.Error("Invalid number for fog density");

                case "min":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog minimum: {config.FogMin:F2}. Use '/dv fog min [value]' (0.0-1.0)");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float fogMin))
                    {
                        config.FogMin = Math.Clamp(fogMin, 0f, 1f);
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success($"Fog minimum set to {config.FogMin:F2}");
                    }
                    return TextCommandResult.Error("Invalid number for fog minimum");

                case "weight":
                case "weights":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog weights: color={config.FogColorWeight:F2} density={config.FogDensityWeight:F2} min={config.FogMinWeight:F2}. Use '/dv fog weight [color|density|min] [value]'");
                    }
                    var weightParts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (weightParts.Length >= 2 &&
                        float.TryParse(weightParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float weightVal))
                    {
                        weightVal = Math.Clamp(weightVal, 0f, 1f);
                        switch (weightParts[0].ToLowerInvariant())
                        {
                            case "color":
                                config.FogColorWeight = weightVal;
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Fog color weight set to {config.FogColorWeight:F2}");
                            case "density":
                                config.FogDensityWeight = weightVal;
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Fog density weight set to {config.FogDensityWeight:F2}");
                            case "min":
                                config.FogMinWeight = weightVal;
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Fog min weight set to {config.FogMinWeight:F2}");
                        }
                    }
                    return TextCommandResult.Error("Usage: /dv fog weight [color|density|min] [value] (0.0-1.0)");

                case "transition":
                case "speed":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog transition speed: {config.FogTransitionSpeed:F2}s. Use '/dv fog transition [seconds]'");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float transSpeed))
                    {
                        config.FogTransitionSpeed = Math.Clamp(transSpeed, 0.1f, 10f);
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success($"Fog transition speed set to {config.FogTransitionSpeed:F2}s");
                    }
                    return TextCommandResult.Error("Invalid number for transition speed");

                case "flat":
                case "flatfog":
                case "horizon":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Flat fog (horizon): density={config.FlatFogDensity:F4}, weight={config.FlatFogDensityWeight:F2}, Y offset={config.FlatFogYOffset:F0}. Use '/dv fog flat [density|weight|yoffset] [value]'");
                    }
                    var flatParts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (flatParts.Length >= 2 &&
                        float.TryParse(flatParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float flatVal))
                    {
                        switch (flatParts[0].ToLowerInvariant())
                        {
                            case "density":
                                config.FlatFogDensity = Math.Max(0f, flatVal);
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Flat fog density set to {config.FlatFogDensity:F4}");
                            case "weight":
                                config.FlatFogDensityWeight = Math.Clamp(flatVal, 0f, 1f);
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Flat fog weight set to {config.FlatFogDensityWeight:F2}");
                            case "yoffset":
                            case "y":
                            case "offset":
                                config.FlatFogYOffset = flatVal;
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Flat fog Y offset set to {config.FlatFogYOffset:F0}");
                        }
                    }
                    return TextCommandResult.Error("Usage: /dv fog flat [density|weight|yoffset] [value]");

                case "intensity":
                case "distance":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog intensity: edge={config.FogEdgeIntensity:F2}, interior={config.FogInteriorIntensity:F2}, full at {config.FogDistanceFullIntensity:F0} blocks, approach={config.FogApproachDistance:F0} blocks. Use '/dv fog intensity [edge|interior|distance|approach] [value]'");
                    }
                    var intensityParts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (intensityParts.Length >= 2 &&
                        float.TryParse(intensityParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float intensityVal))
                    {
                        switch (intensityParts[0].ToLowerInvariant())
                        {
                            case "edge":
                                config.FogEdgeIntensity = Math.Clamp(intensityVal, 0f, 2f);
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Edge fog intensity set to {config.FogEdgeIntensity:F2}");
                            case "interior":
                                config.FogInteriorIntensity = Math.Clamp(intensityVal, 0f, 3f);
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Interior fog intensity set to {config.FogInteriorIntensity:F2}");
                            case "distance":
                            case "dist":
                            case "full":
                                config.FogDistanceFullIntensity = Math.Max(1f, intensityVal);
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Full intensity distance set to {config.FogDistanceFullIntensity:F0} blocks");
                            case "approach":
                                config.FogApproachDistance = Math.Max(1f, intensityVal);
                                SaveConfig();
                                BroadcastFogConfig();
                                return TextCommandResult.Success($"Approach distance set to {config.FogApproachDistance:F0} blocks");
                        }
                    }
                    return TextCommandResult.Error("Usage: /dv fog intensity [edge|interior|distance|approach] [value]");

                case "smoothing":
                case "interp":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return TextCommandResult.Success($"Fog interpolation speed: {config.FogInterpolationSpeed:F2} per second. Use '/dv fog smoothing [value]'");
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float smoothVal))
                    {
                        config.FogInterpolationSpeed = Math.Clamp(smoothVal, 0.1f, 5f);
                        SaveConfig();
                        BroadcastFogConfig();
                        return TextCommandResult.Success($"Fog interpolation speed set to {config.FogInterpolationSpeed:F2} per second");
                    }
                    return TextCommandResult.Error("Invalid number for interpolation speed");

                case "reset":
                case "defaults":
                    // Reset all fog values to defaults
                    config.FogEffectEnabled = true;
                    config.FogColorR = 0.55f;
                    config.FogColorG = 0.25f;
                    config.FogColorB = 0.15f;
                    config.FogDensity = 0.025f;
                    config.FogMin = 0.15f;
                    config.FogColorWeight = 0.7f;
                    config.FogDensityWeight = 0.5f;
                    config.FogMinWeight = 0.6f;
                    config.FogTransitionSpeed = 0.5f;
                    config.FlatFogDensity = 0.015f;
                    config.FlatFogDensityWeight = 0.8f;
                    config.FlatFogYOffset = -50f;
                    config.FogEdgeIntensity = 0.4f;
                    config.FogInteriorIntensity = 1.2f;
                    config.FogDistanceFullIntensity = 48f;
                    config.FogApproachDistance = 20f;
                    config.FogInterpolationSpeed = 0.5f;
                    SaveConfig();
                    BroadcastFogConfig();
                    return TextCommandResult.Success("Fog settings reset to defaults (smooth distance and devastation-level based fog)");

                case "":
                case "info":
                case "status":
                    return SendChatLines(args, new[]
                    {
                        "=== Devastation Fog Settings ===",
                        $"Enabled: {config.FogEffectEnabled}",
                        $"Color (RGB): {config.FogColorR:F2}, {config.FogColorG:F2}, {config.FogColorB:F2}",
                        $"Density: {config.FogDensity:F4}",
                        $"Minimum fog: {config.FogMin:F2}",
                        $"Weights: color={config.FogColorWeight:F2}, density={config.FogDensityWeight:F2}, min={config.FogMinWeight:F2}",
                        "",
                        "=== Flat Fog (Horizon Obscuring) ===",
                        $"Flat fog density: {config.FlatFogDensity:F4}",
                        $"Flat fog weight: {config.FlatFogDensityWeight:F2}",
                        $"Flat fog Y offset: {config.FlatFogYOffset:F0}",
                        "",
                        "=== Distance and Devastation Level ===",
                        $"Edge chunk intensity: {config.FogEdgeIntensity:F2} (at boundary)",
                        $"Interior chunk intensity: {config.FogInteriorIntensity:F2} (multiplier)",
                        $"Full intensity distance: {config.FogDistanceFullIntensity:F0} blocks",
                        $"Approach distance: {config.FogApproachDistance:F0} blocks (fog starts outside devastation)",
                        $"Interpolation speed: {config.FogInterpolationSpeed:F2} per second",
                        "",
                        "Commands:",
                        "  /dv fog [on|off] - Enable or disable fog effect",
                        "  /dv fog color [r] [g] [b] - Set fog color (0.0-1.0)",
                        "  /dv fog density [value] - Set fog density",
                        "  /dv fog min [value] - Set minimum fog level",
                        "  /dv fog weight [color|density|min] [value] - Set effect weights",
                        "  /dv fog flat [density|weight|yoffset] [value] - Configure horizon fog",
                        "  /dv fog intensity [edge|interior|distance|approach] [value] - Configure intensity",
                        "  /dv fog smoothing [value] - Set interpolation speed (0.1-5.0)",
                        "  /dv fog reset - Reset all fog settings to defaults"
                    }, "Fog settings sent to chat");

                default:
                    return TextCommandResult.Error($"Unknown fog setting: {setting}. Use: on, off, color, density, min, weight, flat, intensity, smoothing, reset, or info");
            }
        }

        private TextCommandResult HandleResetCommand(TextCommandCallingArgs args)
        {
            string confirm = (args.Parsers[0].GetValue() as string ?? "").ToLowerInvariant();

            if (confirm != "confirm")
            {
                return SendChatLines(args, new[]
                {
                    "This will reset ALL config values to defaults:",
                    "  - Speed multiplier",
                    "  - Max sources, metastasis threshold",
                    "  - Chunk spreading settings",
                    "  - Rift ward settings",
                    "  - Fog effect settings",
                    "",
                    "Type '/dv reset confirm' to proceed."
                });
            }

            // Create fresh default config
            config = new SpreadingDevastationConfig();
            SaveConfig();

            // Mark fog config as dirty to sync to clients
            BroadcastFogConfig();

            // Rebuild rift ward cache with new radius
            RebuildProtectedChunkCache();

            return TextCommandResult.Success("All config values have been reset to defaults.");
        }

        private TextCommandResult HandleAddCommand(TextCommandCallingArgs args, bool isHealing)
        {
            IServerPlayer player = args.Caller.Player as IServerPlayer;
            if (player == null) return TextCommandResult.Error("This command must be run by a player");

            BlockSelection blockSel = player.CurrentBlockSelection;
            if (blockSel == null)
            {
                return TextCommandResult.Error($"Look at a block to mark it as a {(isHealing ? "healing" : "devastation")} source");
            }

            BlockPos pos = blockSel.Position.Copy();

            // Check if already exists
            if (devastationSources.Any(s => s.Pos.Equals(pos)))
            {
                return TextCommandResult.Error("This block is already a source (use remove to change it)");
            }

            // Parse optional parameters from remaining args
            int range = config.DefaultRange;
            int amount = config.DefaultAmount;

            // Parse arguments - they come as pairs: "range" <value> "amount" <value>
            for (int i = 0; i < args.Parsers.Count - 1; i += 2)
            {
                string keyword = args.Parsers[i].GetValue() as string;
                if (string.IsNullOrEmpty(keyword)) continue;

                int? value = args.Parsers[i + 1].GetValue() as int?;
                if (!value.HasValue) continue;

                if (keyword == "range")
                {
                    range = Math.Clamp(value.Value, 1, 128);
                }
                else if (keyword == "amount")
                {
                    amount = Math.Clamp(value.Value, 1, 100);
                }
            }

            // If at cap, remove oldest source to make room
            if (devastationSources.Count >= config.MaxSources)
            {
                RemoveOldestSources(1);
            }

            devastationSources.Add(new DevastationSource
            {
                Pos = pos,
                Range = range,
                Amount = amount,
                CurrentRadius = Math.Min(3.0, range),
                IsHealing = isHealing,
                SourceId = GenerateSourceId(),
                IsProtected = true, // Manually added sources are protected from auto-removal
                MetastasisThreshold = config.MetastasisThreshold
            });

            string action = isHealing ? "healing" : "devastation";
            return TextCommandResult.Success($"Added {action} source at {pos} (range: {range}, amount: {amount} blocks per tick)");
        }

        private TextCommandResult HandleRemoveCommand(TextCommandCallingArgs args)
        {
            IServerPlayer player = args.Caller.Player as IServerPlayer;
            string removeArg = args.Parsers[0].GetValue() as string;

            if (removeArg == "all")
            {
                int count = devastationSources.Count;
                devastationSources.Clear();
                return TextCommandResult.Success($"Removed all {count} devastation sources");
            }
            else if (removeArg == "saturated")
            {
                int removed = devastationSources.RemoveAll(s => s.IsSaturated);
                return TextCommandResult.Success($"Removed {removed} saturated devastation sources");
            }
            else if (removeArg == "metastasis")
            {
                int removed = devastationSources.RemoveAll(s => s.IsMetastasis);
                return TextCommandResult.Success($"Removed {removed} metastasis sources (kept original sources)");
            }
            else
            {
                if (player == null) return TextCommandResult.Error("This command must be run by a player");

                BlockSelection blockSel = player.CurrentBlockSelection;
                if (blockSel == null)
                {
                    return TextCommandResult.Error("Look at a block to remove it as a devastation source, or use 'remove [all|saturated|metastasis]'");
                }

                BlockPos pos = blockSel.Position;
                int removed = devastationSources.RemoveAll(s => s.Pos.Equals(pos));

                if (removed > 0)
                {
                    return TextCommandResult.Success($"Removed devastation source at {pos}");
                }
                else
                {
                    return TextCommandResult.Error("No devastation source found at this location");
                }
            }
        }

        private TextCommandResult HandleListCommand(TextCommandCallingArgs args)
        {
            if (devastationSources.Count == 0)
            {
                return TextCommandResult.Success("No manual devastation sources set");
            }

            string arg = args.Parsers[0].GetValue() as string;

            // Check if it's a summary request
            if (arg == "summary")
            {
                return ShowListSummary(args);
            }

            // Parse limit (default to 10)
            int limit = 10;
            if (!string.IsNullOrEmpty(arg) && int.TryParse(arg, out int parsedLimit))
            {
                limit = Math.Clamp(parsedLimit, 1, 100);
            }

            int originalCount = devastationSources.Count(s => !s.IsMetastasis);
            int metastasisCount = devastationSources.Count(s => s.IsMetastasis);
            int saturatedCount = devastationSources.Count(s => s.IsSaturated);

            var lines = new List<string>
            {
                $"Devastation sources ({devastationSources.Count}/{config.MaxSources} cap, {originalCount} original, {metastasisCount} metastasis, {saturatedCount} saturated):"
            };

            // Sort: active first, then by generation, then by total blocks devastated
            var sortedSources = devastationSources
                .OrderBy(s => s.IsSaturated ? 1 : 0)
                .ThenBy(s => s.GenerationLevel)
                .ThenByDescending(s => s.BlocksDevastatedTotal)
                .Take(limit)
                .ToList();

            foreach (var source in sortedSources)
            {
                string type = source.IsHealing ? "HEAL" : "DEV";
                string genInfo = source.IsMetastasis ? $"G{source.GenerationLevel}" : "Orig";
                string statusLabel = GetSourceStatusLabel(source);
                string idInfo = !string.IsNullOrEmpty(source.SourceId) ? $"#{source.SourceId}" : "";

                lines.Add($"  [{type}] [{genInfo}] {statusLabel}{idInfo} {source.Pos} R:{source.CurrentRadius:F0}/{source.Range} Tot:{source.BlocksDevastatedTotal}");
            }

            if (devastationSources.Count > limit)
            {
                lines.Add($"  ... and {devastationSources.Count - limit} more. Use '/devastate list {limit + 10}' or '/devastate list summary'");
            }

            return SendChatLines(args, lines, "Devastation sources listed in chat (scroll to read)");
        }

        private string GetSourceStatusLabel(DevastationSource source)
        {
            if (source.IsSaturated)
            {
                return "[saturated]";
            }

            bool readyToSeed = source.BlocksSinceLastMetastasis >= source.MetastasisThreshold &&
                              source.CurrentRadius >= source.Range;

            if (source.ChildrenSpawned > 0)
            {
                return $"[seeding {source.ChildrenSpawned}]";
            }
            else if (readyToSeed)
            {
                return "[seeding]";
            }
            else
            {
                return "[growing]";
            }
        }

        private TextCommandResult ShowListSummary(TextCommandCallingArgs args)
        {
            int protectedCount = devastationSources.Count(s => s.IsProtected);
            int metastasisCount = devastationSources.Count(s => s.IsMetastasis);
            int saturatedCount = devastationSources.Count(s => s.IsSaturated);
            int healingCount = devastationSources.Count(s => s.IsHealing);
            int growingCount = devastationSources.Count(s => !s.IsSaturated && !s.IsHealing &&
                (s.BlocksSinceLastMetastasis < s.MetastasisThreshold || s.CurrentRadius < s.Range));
            int seedingCount = devastationSources.Count(s => !s.IsSaturated && !s.IsHealing &&
                s.BlocksSinceLastMetastasis >= s.MetastasisThreshold && s.CurrentRadius >= s.Range);

            var lines = new List<string>
            {
                $"=== Devastation Summary ({devastationSources.Count}/{config.MaxSources} cap) ===",
                $"  Protected (manual): {protectedCount} (never auto-removed)",
                $"  Metastasis children: {metastasisCount}",
                $"  Healing sources: {healingCount}",
                $"  Growing: {growingCount}",
                $"  Seeding (ready to spawn): {seedingCount}",
                $"  Saturated (done): {saturatedCount}"
            };

            // Group by generation level
            var byGeneration = devastationSources
                .GroupBy(s => s.GenerationLevel)
                .OrderBy(g => g.Key)
                .ToList();

            if (byGeneration.Count > 0)
            {
                lines.Add("  By Generation:");
                foreach (var gen in byGeneration)
                {
                    int growing = gen.Count(s => !s.IsSaturated && (s.BlocksSinceLastMetastasis < s.MetastasisThreshold || s.CurrentRadius < s.Range));
                    int seeding = gen.Count(s => !s.IsSaturated && s.BlocksSinceLastMetastasis >= s.MetastasisThreshold && s.CurrentRadius >= s.Range);
                    int sat = gen.Count(s => s.IsSaturated);
                    long totalBlocks = gen.Sum(s => (long)s.BlocksDevastatedTotal);
                    string genLabel = gen.Key == 0 ? "Origin" : $"Gen {gen.Key}";
                    lines.Add($"    {genLabel}: {gen.Count()} ({growing} growing, {seeding} seeding, {sat} saturated) - {totalBlocks:N0} blocks");
                }
            }

            // Total stats
            long grandTotalBlocks = devastationSources.Sum(s => (long)s.BlocksDevastatedTotal);
            lines.Add($"  Total blocks devastated: {grandTotalBlocks:N0}");

            if (devastationSources.Count >= config.MaxSources)
            {
                lines.Add("  Warning: At source cap - oldest sources will be removed for new metastasis");
            }

            return SendChatLines(args, lines, "Devastation summary sent to chat (scrollable)");
        }

        private TextCommandResult HandleMaxSourcesCommand(TextCommandCallingArgs args)
        {
            int? maxArg = args.Parsers[0].GetValue() as int?;

            if (!maxArg.HasValue)
            {
                return SendChatLines(args, new[]
                {
                    $"Current max sources cap: {config.MaxSources}",
                    $"Active sources: {devastationSources.Count}/{config.MaxSources}",
                    "Usage: /devastate maxsources [number] (e.g., 20, 50, 100)"
                }, "Max sources info sent to chat");
            }

            int newMax = Math.Clamp(maxArg.Value, 1, 1000);
            config.MaxSources = newMax;
            SaveConfig();

            string warning = "";
            if (devastationSources.Count >= config.MaxSources)
            {
                warning = $" Warning: Already at or above cap ({devastationSources.Count} sources). No new metastasis will spawn.";
            }

            return TextCommandResult.Success($"Max sources cap set to {config.MaxSources}{warning}");
        }

        private TextCommandResult HandleMaxAttemptsCommand(TextCommandCallingArgs args)
        {
            int? attemptsArg = args.Parsers[0].GetValue() as int?;

            if (!attemptsArg.HasValue)
            {
                return SendChatLines(args, new[]
                {
                    $"Current max failed spawn attempts: {config.MaxFailedSpawnAttempts}",
                    "Usage: /devastate maxattempts [number] (e.g., 5, 10, 20)"
                }, "Max attempts info sent to chat");
            }

            int newAttempts = Math.Clamp(attemptsArg.Value, 1, 100);
            config.MaxFailedSpawnAttempts = newAttempts;
            SaveConfig();

            return TextCommandResult.Success($"Max failed spawn attempts set to {config.MaxFailedSpawnAttempts}");
        }

        private TextCommandResult HandleAirContactCommand(TextCommandCallingArgs args)
        {
            string onOff = args.Parsers[0].GetValue() as string;

            if (string.IsNullOrEmpty(onOff))
            {
                string status = config.RequireSourceAirContact ? "ON" : "OFF";
                return SendChatLines(args, new[]
                {
                    $"Surface spreading (air contact): {status}",
                    "Usage: /devastate aircontact [on|off]"
                }, "Air contact setting sent to chat");
            }

            if (onOff.ToLower() == "on" || onOff == "1" || onOff.ToLower() == "true")
            {
                config.RequireSourceAirContact = true;
                SaveConfig();
                return TextCommandResult.Success("Surface spreading ENABLED - new metastasis sources must be adjacent to air");
            }
            else if (onOff.ToLower() == "off" || onOff == "0" || onOff.ToLower() == "false")
            {
                config.RequireSourceAirContact = false;
                SaveConfig();
                return TextCommandResult.Success("Surface spreading DISABLED - metastasis sources can spawn anywhere");
            }
            else
            {
                return TextCommandResult.Error("Invalid value. Use: on, off, 1, 0, true, or false");
            }
        }

        private TextCommandResult HandleMarkersCommand(TextCommandCallingArgs args)
        {
            string onOff = args.Parsers[0].GetValue() as string;

            if (string.IsNullOrEmpty(onOff))
            {
                string status = config.ShowSourceMarkers ? "ON" : "OFF";
                return SendChatLines(args, new[]
                {
                    $"Source markers: {status}",
                    "Usage: /devastate markers [on|off]"
                }, "Marker setting sent to chat");
            }

            if (onOff.Equals("on", StringComparison.OrdinalIgnoreCase) || onOff == "1" || onOff.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                config.ShowSourceMarkers = true;
                SaveConfig();
                return TextCommandResult.Success("Source markers ENABLED");
            }
            else if (onOff.Equals("off", StringComparison.OrdinalIgnoreCase) || onOff == "0" || onOff.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                config.ShowSourceMarkers = false;
                SaveConfig();
                return TextCommandResult.Success("Source markers DISABLED");
            }
            else
            {
                return TextCommandResult.Error("Invalid value. Use: on, off, 1, 0, true, or false");
            }
        }

        private TextCommandResult HandleDebugCommand(TextCommandCallingArgs args)
        {
            string onOff = args.Parsers[0].GetValue() as string;

            if (string.IsNullOrEmpty(onOff))
            {
                string status = config.DebugLogging ? "ON" : "OFF";
                return SendChatLines(args, new[]
                {
                    $"Verbose debug logging: {status}",
                    "Usage: /devastate debug [on|off]",
                    "Leave this OFF in normal play. It logs per-chunk and per-particle",
                    "diagnostics that can fill the server log over time."
                }, "Debug logging setting sent to chat");
            }

            if (onOff.Equals("on", StringComparison.OrdinalIgnoreCase) || onOff == "1" || onOff.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                config.DebugLogging = true;
                SaveConfig();
                return TextCommandResult.Success("Verbose debug logging ENABLED. Turn it OFF again when done so it does not fill the server log.");
            }
            else if (onOff.Equals("off", StringComparison.OrdinalIgnoreCase) || onOff == "0" || onOff.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                config.DebugLogging = false;
                SaveConfig();
                return TextCommandResult.Success("Verbose debug logging DISABLED");
            }
            else
            {
                return TextCommandResult.Error("Invalid value. Use: on, off, 1, 0, true, or false");
            }
        }

        private TextCommandResult HandleDiagonalCommand(TextCommandCallingArgs args)
        {
            string onOff = args.Parsers[0].GetValue() as string;

            if (string.IsNullOrEmpty(onOff))
            {
                string status = config.DiagonalSpreadingEnabled ? "ON" : "OFF";
                return SendChatLines(args, new[]
                {
                    $"Diagonal spreading: {status}",
                    "When ON, devastation spreads in 26 directions (including diagonals)",
                    "When OFF, devastation spreads in 6 cardinal directions only",
                    "Usage: /devastate diagonal [on|off]"
                }, "Diagonal setting sent to chat");
            }

            if (onOff.Equals("on", StringComparison.OrdinalIgnoreCase) || onOff == "1" || onOff.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                config.DiagonalSpreadingEnabled = true;
                SaveConfig();
                return TextCommandResult.Success("Diagonal spreading ENABLED - spreading in 26 directions (catches isolated blocks like leaves)");
            }
            else if (onOff.Equals("off", StringComparison.OrdinalIgnoreCase) || onOff == "0" || onOff.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                config.DiagonalSpreadingEnabled = false;
                SaveConfig();
                return TextCommandResult.Success("Diagonal spreading DISABLED - spreading in 6 cardinal directions only");
            }
            else
            {
                return TextCommandResult.Error("Invalid value. Use: on, off, 1, 0, true, or false");
            }
        }

        private TextCommandResult HandleMinYCommand(TextCommandCallingArgs args)
        {
            int? levelArg = args.Parsers[0].GetValue() as int?;

            if (!levelArg.HasValue)
            {
                return SendChatLines(args, new[]
                {
                    $"Current minimum Y level: {config.MinYLevel}",
                    "Usage: /devastate miny [level] (e.g., 0, -64, 50)"
                }, "Min Y info sent to chat");
            }

            config.MinYLevel = levelArg.Value;
            SaveConfig();

            return TextCommandResult.Success($"Minimum Y level for new sources set to {config.MinYLevel}");
        }

        /// <summary>
        /// Handles /devastate machine [status|locate|restore].
        /// The Great Machine is the once-per-world story structure whose core block,
        /// when broken by a player, permanently stops all devastation spread.
        /// </summary>
        private TextCommandResult HandleMachineCommand(TextCommandCallingArgs args)
        {
            string action = (args.Parsers[0].GetValue() as string)?.ToLowerInvariant();

            switch (action)
            {
                case null:
                case "":
                case "status":
                {
                    string state = machineDestroyed
                        ? "DESTROYED. Devastation is permanently stopped in this world."
                        : "intact. Devastation behaves normally.";
                    return TextCommandResult.Success($"Great Machine core: {state}");
                }

                case "locate":
                {
                    var storySys = sapi.ModLoader.GetModSystem<GenStoryStructures>();
                    var loc = storySys?.Structures?.Get("greatmachine");
                    if (loc == null)
                    {
                        return TextCommandResult.Error("No Great Machine location exists in this world. The spot is chosen the first time the world loads with this mod installed, and story locations must be enabled in the world config.");
                    }
                    BlockPos center = loc.CenterPos;
                    string generated = loc.DidGenerate ? "yes" : "not yet (its chunks have not been generated)";
                    return TextCommandResult.Success($"Great Machine center: {center.X}, {center.Y}, {center.Z} (absolute coordinates). Placed in the world: {generated}. Teleport there with /wgen story tp greatmachine");
                }

                case "restore":
                {
                    if (!machineDestroyed) return TextCommandResult.Success("The Great Machine is already intact.");
                    machineDestroyed = false;
                    isPaused = false;
                    sapi.WorldManager.SaveGame.StoreData("greatMachineDestroyed", SerializerUtil.Serialize(false));
                    sapi.WorldManager.SaveGame.StoreData("devastationPaused", SerializerUtil.Serialize(false));
                    sapi.BroadcastMessageToAllGroups(
                        "Distant gears grind back into motion. The Great Machine lives again, and the devastation stirs once more.",
                        EnumChatType.Notification);
                    return TextCommandResult.Success("Great Machine restored and devastation spreading resumed. Note: this does not place the core block back in the structure. Use /devastate machine locate to find it.");
                }

                default:
                    return TextCommandResult.Error("Unknown action. Use: /devastate machine [status|locate|restore]");
            }
        }

        private TextCommandResult HandleStatusCommand(TextCommandCallingArgs args)
        {
            string statusText = isPaused ? "PAUSED" : "RUNNING";
            bool stormActive = IsTemporalStormActive();
            double effectiveSpeed = GetEffectiveSpeedMultiplier();

            var lines = new List<string>
            {
                $"Devastation status: {statusText}" + (machineDestroyed ? " (Great Machine core destroyed, permanently off)" : ""),
                $"Speed multiplier: {config.SpeedMultiplier:F2}x" + (stormActive ? $" (STORM ACTIVE: {effectiveSpeed:F1}x effective)" : ""),
                $"Temporal storm effects: {(config.TemporalStormEffectsEnabled ? "ON" : "OFF")} (storm boost: {config.TemporalStormSpeedMultiplier:F1}x, spawn: {(config.TemporalStormSpawnEnabled ? "ON" : "OFF")})",
                $"Active sources: {devastationSources.Count}/{config.MaxSources}",
                $"Surface spreading: {(config.RequireSourceAirContact ? "ON" : "OFF")}",
                $"Diagonal spreading: {(config.DiagonalSpreadingEnabled ? "ON (26 dirs)" : "OFF (6 dirs)")}",
                $"Min Y level: {config.MinYLevel}",
                $"Child spawn delay: {config.ChildSpawnDelaySeconds}s",
                $"Max failed attempts: {config.MaxFailedSpawnAttempts}"
            };
            return SendChatLines(args, lines, "Status sent to chat (scrollable)");
        }

        private TextCommandResult HandleChunkCommand(TextCommandCallingArgs args)
        {
            string action = args.Parsers[0].GetValue() as string;
            string value = args.Parsers[1].GetValue() as string;

            // Handle configuration commands first (don't require looking at a block)
            if (action == "spawn")
            {
                return HandleChunkSpawnCommand(args, value);
            }
            else if (action == "drain")
            {
                return HandleChunkDrainCommand(value);
            }
            else if (action == "spread")
            {
                return HandleChunkSpreadCommand(value);
            }
            else if (action == "spreadchance")
            {
                return HandleChunkSpreadChanceCommand(value);
            }
            else if (action == "list")
            {
                return HandleChunkListCommand(args);
            }
            else if (action == "perf" || action == "performance")
            {
                return HandleChunkPerfCommand(args);
            }
            else if (action == "repair")
            {
                return HandleChunkRepairCommand();
            }
            else if (action == "analyze")
            {
                return HandleChunkAnalyzeCommand(args);
            }
            else if (action == "fix")
            {
                return HandleChunkFixCommand(args);
            }
            else if (action == "unrepairable")
            {
                return HandleChunkUnrepairableCommand(args, value);
            }
            else if (action == "remove")
            {
                return HandleChunkRemoveCommand(args, value);
            }
            else
            {
                return HandleChunkMarkCommand(args);
            }
        }

        private TextCommandResult HandleChunkSpawnCommand(TextCommandCallingArgs args, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return SendChatLines(args, new[]
                {
                    "=== Mob Spawn Settings ===",
                    $"Spawn interval: {config.ChunkSpawnIntervalMinHours:F2}-{config.ChunkSpawnIntervalMaxHours:F2} game hours (random)",
                    $"Cooldown after spawn: {config.ChunkSpawnCooldownHours:F2} game hours",
                    $"Distance from player: {config.ChunkSpawnMinDistance}-{config.ChunkSpawnMaxDistance} blocks",
                    $"Max mobs per chunk: {config.ChunkSpawnMaxMobsPerChunk}",
                    "",
                    "Subcommands:",
                    "  /dv chunk spawn interval [min] [max] - Set random interval range (hours)",
                    "  /dv chunk spawn cooldown [hours] - Set cooldown after spawn",
                    "  /dv chunk spawn distance [min] [max] - Set spawn distance from player",
                    "  /dv chunk spawn maxmobs [count] - Set max mobs per chunk",
                    "  /dv chunk spawn reset - Reset mob counts in all chunks"
                }, "Spawn settings sent to chat");
            }

            // Parse subcommand
            string[] parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string subCmd = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";

            if (subCmd == "interval")
            {
                if (parts.Length < 3)
                {
                    return SendChatLines(args, new[]
                    {
                        $"Current interval: {config.ChunkSpawnIntervalMinHours:F2}-{config.ChunkSpawnIntervalMaxHours:F2} game hours",
                        "Usage: /dv chunk spawn interval [min] [max]",
                        "Example: /dv chunk spawn interval 0.5 1.0 (30-60 in-game minutes)"
                    }, "Interval info sent to chat");
                }

                if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double minHours) ||
                    !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double maxHours))
                {
                    return TextCommandResult.Error("Invalid numbers. Usage: /dv chunk spawn interval [min] [max]");
                }

                if (minHours > maxHours)
                {
                    (minHours, maxHours) = (maxHours, minHours); // Swap if reversed
                }

                config.ChunkSpawnIntervalMinHours = Math.Clamp(minHours, 0.01, 100.0);
                config.ChunkSpawnIntervalMaxHours = Math.Clamp(maxHours, 0.01, 100.0);
                SaveConfig();
                return TextCommandResult.Success($"Spawn interval set to {config.ChunkSpawnIntervalMinHours:F2}-{config.ChunkSpawnIntervalMaxHours:F2} game hours");
            }
            else if (subCmd == "cooldown")
            {
                if (parts.Length < 2)
                {
                    return SendChatLines(args, new[]
                    {
                        $"Current cooldown: {config.ChunkSpawnCooldownHours:F2} game hours",
                        "Usage: /dv chunk spawn cooldown [hours]",
                        "Example: /dv chunk spawn cooldown 4 (4 hour minimum between spawns)"
                    }, "Cooldown info sent to chat");
                }

                if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double cooldown))
                {
                    return TextCommandResult.Error("Invalid number. Usage: /dv chunk spawn cooldown [hours]");
                }

                config.ChunkSpawnCooldownHours = Math.Clamp(cooldown, 0.0, 100.0);
                SaveConfig();
                return TextCommandResult.Success($"Spawn cooldown set to {config.ChunkSpawnCooldownHours:F2} game hours");
            }
            else if (subCmd == "distance")
            {
                if (parts.Length < 3)
                {
                    return SendChatLines(args, new[]
                    {
                        $"Current distance: {config.ChunkSpawnMinDistance}-{config.ChunkSpawnMaxDistance} blocks from player",
                        "Usage: /dv chunk spawn distance [min] [max]",
                        "Example: /dv chunk spawn distance 16 48"
                    }, "Distance info sent to chat");
                }

                if (!int.TryParse(parts[1], out int minDist) || !int.TryParse(parts[2], out int maxDist))
                {
                    return TextCommandResult.Error("Invalid numbers. Usage: /dv chunk spawn distance [min] [max]");
                }

                if (minDist > maxDist)
                {
                    (minDist, maxDist) = (maxDist, minDist); // Swap if reversed
                }

                config.ChunkSpawnMinDistance = Math.Clamp(minDist, 1, 256);
                config.ChunkSpawnMaxDistance = Math.Clamp(maxDist, 1, 256);
                SaveConfig();
                return TextCommandResult.Success($"Spawn distance set to {config.ChunkSpawnMinDistance}-{config.ChunkSpawnMaxDistance} blocks from player");
            }
            else if (subCmd == "maxmobs")
            {
                if (parts.Length < 2)
                {
                    return SendChatLines(args, new[]
                    {
                        $"Current max mobs per chunk: {config.ChunkSpawnMaxMobsPerChunk}",
                        "Usage: /dv chunk spawn maxmobs [count]",
                        "Example: /dv chunk spawn maxmobs 5"
                    }, "Max mobs info sent to chat");
                }

                if (!int.TryParse(parts[1], out int maxMobs))
                {
                    return TextCommandResult.Error("Invalid number. Usage: /dv chunk spawn maxmobs [count]");
                }

                config.ChunkSpawnMaxMobsPerChunk = Math.Clamp(maxMobs, 0, 100);
                SaveConfig();
                return TextCommandResult.Success($"Max mobs per chunk set to {config.ChunkSpawnMaxMobsPerChunk}");
            }
            else if (subCmd == "reset")
            {
                int resetCount = 0;
                foreach (var chunk in devastatedChunks.Values)
                {
                    if (chunk.MobsSpawned > 0)
                    {
                        chunk.MobsSpawned = 0;
                        chunk.NextSpawnTime = 0;
                        resetCount++;
                    }
                }
                return TextCommandResult.Success($"Reset mob counts in {resetCount} chunks. Spawning can resume.");
            }
            else
            {
                return TextCommandResult.Error("Unknown spawn subcommand. Use: interval, cooldown, distance, maxmobs, reset");
            }
        }

        private TextCommandResult HandleChunkDrainCommand(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return TextCommandResult.Success($"Current stability drain rate: {config.ChunkStabilityDrainRate:F4} per 500ms tick (~{config.ChunkStabilityDrainRate * 2 * 100:F2}% per second). Use '/dv chunk drain [rate]' to set.");
            }

            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double rate))
            {
                return TextCommandResult.Error("Invalid number. Usage: /dv chunk drain [rate]");
            }

            config.ChunkStabilityDrainRate = Math.Clamp(rate, 0.0, 1.0);
            SaveConfig();
            return TextCommandResult.Success($"Chunk stability drain rate set to {config.ChunkStabilityDrainRate:F4} (~{config.ChunkStabilityDrainRate * 2 * 100:F2}%/sec)");
        }

        private TextCommandResult HandleChunkSpreadCommand(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                string status = config.ChunkSpreadEnabled ? "ON" : "OFF";
                return TextCommandResult.Success($"Chunk spread: {status}. Spread chance: {config.ChunkSpreadChance * 100:F1}% every {config.ChunkSpreadIntervalSeconds:F0}s (at 1x speed). Usage: /dv chunk spread [on|off]");
            }

            if (value.Equals("on", StringComparison.OrdinalIgnoreCase) || value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                config.ChunkSpreadEnabled = true;
                SaveConfig();
                return TextCommandResult.Success("Chunk spreading ENABLED - devastated chunks can spread to neighbors");
            }
            else if (value.Equals("off", StringComparison.OrdinalIgnoreCase) || value == "0" || value.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                config.ChunkSpreadEnabled = false;
                SaveConfig();
                return TextCommandResult.Success("Chunk spreading DISABLED - devastated chunks will not spread");
            }
            else
            {
                return TextCommandResult.Error("Invalid value. Use: on, off, 1, 0, true, or false");
            }
        }

        private TextCommandResult HandleChunkSpreadChanceCommand(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return TextCommandResult.Success($"Current spread chance: {config.ChunkSpreadChance * 100:F1}%. Check interval: {config.ChunkSpreadIntervalSeconds:F0}s (at 1x speed). Usage: /dv chunk spreadchance [percent]");
            }

            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double percent))
            {
                return TextCommandResult.Error("Invalid number. Usage: /dv chunk spreadchance [percent]");
            }

            config.ChunkSpreadChance = Math.Clamp(percent / 100.0, 0.0, 1.0);
            SaveConfig();
            return TextCommandResult.Success($"Chunk spread chance set to {config.ChunkSpreadChance * 100:F1}%");
        }

        private TextCommandResult HandleChunkListCommand(TextCommandCallingArgs args)
        {
            if (devastatedChunks.Count == 0)
            {
                return TextCommandResult.Success("No devastated chunks");
            }

            var lines = new List<string> { $"Devastated chunks ({devastatedChunks.Count}):" };
            foreach (var chunk in devastatedChunks.Values.Take(20))
            {
                string status = chunk.IsFullyDevastated ? "fully devastated" : $"{chunk.DevastationLevel:P0} devastated";
                int frontierCount = chunk.DevastationFrontier?.Count ?? 0;
                lines.Add($"  ({chunk.ChunkX}, {chunk.ChunkZ}): {status}, {chunk.BlocksDevastated} blocks, frontier: {frontierCount}");
            }
            if (devastatedChunks.Count > 20)
            {
                lines.Add($"  ... and {devastatedChunks.Count - 20} more");
            }
            return SendChatLines(args, lines, "Chunk list sent to chat");
        }

        private TextCommandResult HandleChunkPerfCommand(TextCommandCallingArgs args)
        {
            var stats = GetPerformanceStats();
            int activeChunks = devastatedChunks.Values.Count(c => !c.IsFullyDevastated);
            int stuckChunks = devastatedChunks.Values.Count(c => !c.IsFullyDevastated && c.FrontierInitialized && (c.DevastationFrontier == null || c.DevastationFrontier.Count == 0) && c.BlocksDevastated < 1000);

            var lines = new List<string>
            {
                "=== Chunk Devastation Performance ===",
                $"Avg processing time: {stats.avgTime:F2}ms per tick",
                $"Peak processing time: {stats.peakTime:F2}ms",
                $"Avg tick interval: {stats.avgDt:F0}ms (expected: 500ms)",
                "",
                $"Total chunks: {devastatedChunks.Count}",
                $"Active chunks: {activeChunks}",
                $"Fully devastated: {devastatedChunks.Count - activeChunks}",
                $"Stuck chunks detected: {stuckChunks}",
                $"Chunks queued for repair: {chunksNeedingRepair.Count}",
                "",
                $"Total ticks processed: {totalTicksProcessed}",
                $"Total processing time: {totalProcessingTimeMs / 1000.0:F1}s"
            };

            return SendChatLines(args, lines, "Performance stats sent to chat");
        }

        private TextCommandResult HandleChunkRepairCommand()
        {
            // Force repair all stuck chunks
            int stuckCount = 0;
            foreach (var chunk in devastatedChunks.Values)
            {
                if (!chunk.IsFullyDevastated &&
                    (chunk.DevastationFrontier == null || chunk.DevastationFrontier.Count == 0))
                {
                    long chunkKey = chunk.ChunkKey;
                    if (!chunksNeedingRepair.Contains(chunkKey))
                    {
                        chunksNeedingRepair.Enqueue(chunkKey);
                        stuckCount++;
                    }
                }
            }

            if (stuckCount > 0)
            {
                return TextCommandResult.Success($"Queued {stuckCount} stuck chunks for repair");
            }
            else
            {
                return TextCommandResult.Success("No stuck chunks found");
            }
        }

        private TextCommandResult HandleChunkAnalyzeCommand(TextCommandCallingArgs args)
        {
            IServerPlayer player = args.Caller.Player as IServerPlayer;
            if (player == null) return TextCommandResult.Error("This command must be run by a player");

            BlockSelection blockSel = player.CurrentBlockSelection;
            if (blockSel == null)
            {
                return TextCommandResult.Error("Look at a block to analyze its chunk");
            }

            BlockPos pos = blockSel.Position;
            int chunkX = pos.X / CHUNK_SIZE;
            int chunkZ = pos.Z / CHUNK_SIZE;
            long chunkKey = DevastatedChunk.MakeChunkKey(chunkX, chunkZ);

            if (!devastatedChunks.TryGetValue(chunkKey, out var chunk))
            {
                return TextCommandResult.Error($"Chunk at ({chunkX}, {chunkZ}) is not marked as devastated");
            }

            // Gather detailed diagnostic info
            var lines = new List<string>
            {
                $"=== Chunk Analysis: ({chunkX}, {chunkZ}) ===",
                $"Chunk key: {chunkKey}",
                $"Blocks devastated: {chunk.BlocksDevastated}",
                $"Devastation level: {chunk.DevastationLevel:P1}",
                $"IsFullyDevastated: {chunk.IsFullyDevastated}",
                $"IsUnrepairable: {chunk.IsUnrepairable}",
                $"FrontierInitialized: {chunk.FrontierInitialized}",
                $"Frontier count: {chunk.DevastationFrontier?.Count ?? 0}",
                $"Bleed frontier count: {chunk.BleedFrontier?.Count ?? 0}",
                $"FillInTickCounter: {chunk.FillInTickCounter}",
                $"ConsecutiveEmptyFrontierChecks: {chunk.ConsecutiveEmptyFrontierChecks}",
                $"RepairAttemptCount: {chunk.RepairAttemptCount}/5",
                $"Marked time: {chunk.MarkedTime:F2} hours",
                ""
            };

            // Check frontier blocks validity
            if (chunk.DevastationFrontier != null && chunk.DevastationFrontier.Count > 0)
            {
                lines.Add($"First 5 frontier blocks:");
                foreach (var frontierPos in chunk.DevastationFrontier.Take(5))
                {
                    Block block = sapi.World.BlockAccessor.GetBlock(frontierPos);
                    string blockName = block?.Code?.ToString() ?? "null";
                    bool isDevastated = block != null && IsAlreadyDevastated(block);
                    lines.Add($"  {frontierPos}: {blockName} (devastated: {isDevastated})");
                }
            }
            else
            {
                lines.Add("Frontier is EMPTY - this chunk cannot spread!");
            }

            // Scan chunk for actual devastated blocks
            int startX = chunkX * CHUNK_SIZE;
            int startZ = chunkZ * CHUNK_SIZE;
            int devastatedBlocksFound = 0;
            int convertibleBlocksFound = 0;
            BlockPos sampleDevastatedPos = null;

            for (int dx = 0; dx < CHUNK_SIZE && devastatedBlocksFound < 100; dx += 4)
            {
                for (int dz = 0; dz < CHUNK_SIZE && devastatedBlocksFound < 100; dz += 4)
                {
                    int x = startX + dx;
                    int z = startZ + dz;
                    int surfaceY = sapi.World.BlockAccessor.GetTerrainMapheightAt(new BlockPos(x, 0, z));
                    if (surfaceY <= 0) continue;

                    for (int yOff = -3; yOff <= 3; yOff++)
                    {
                        BlockPos checkPos = new BlockPos(x, surfaceY + yOff, z);
                        Block block = sapi.World.BlockAccessor.GetBlock(checkPos);
                        if (block == null || block.Id == 0) continue;

                        if (IsAlreadyDevastated(block))
                        {
                            devastatedBlocksFound++;
                            if (sampleDevastatedPos == null) sampleDevastatedPos = checkPos.Copy();
                        }
                        else if (TryGetDevastatedForm(block, checkPos, out _, out _))
                        {
                            convertibleBlocksFound++;
                        }
                    }
                }
            }

            lines.Add("");
            lines.Add($"Chunk scan (sampled every 4 blocks):");
            lines.Add($"  Devastated blocks found: {devastatedBlocksFound}");
            lines.Add($"  Convertible blocks found: {convertibleBlocksFound}");
            if (sampleDevastatedPos != null)
            {
                lines.Add($"  Sample devastated at: {sampleDevastatedPos}");
            }

            // Diagnose the problem
            lines.Add("");
            lines.Add("Diagnosis:");
            if (chunk.IsFullyDevastated)
            {
                lines.Add("  Chunk is marked fully devastated - no more spreading needed");
            }
            else if (chunk.DevastationFrontier == null || chunk.DevastationFrontier.Count == 0)
            {
                if (devastatedBlocksFound == 0)
                {
                    lines.Add("  PROBLEM: No frontier AND no devastated blocks found!");
                    lines.Add("  This chunk was likely created but never initialized properly.");
                }
                else if (convertibleBlocksFound == 0)
                {
                    lines.Add("  Frontier empty but no convertible blocks - chunk may be done");
                }
                else
                {
                    lines.Add("  PROBLEM: Has devastated blocks but empty frontier!");
                    lines.Add("  Use '/dv chunk repair' to fix, or '/dv chunk fix' on this chunk");
                }
            }
            else
            {
                lines.Add("  Chunk appears healthy - frontier has blocks to spread from");
            }

            // Check if queued for repair
            if (chunksNeedingRepair.Contains(chunkKey))
            {
                lines.Add("  Note: This chunk is queued for repair");
            }

            return SendChatLines(args, lines, "Chunk analysis sent to chat");
        }

        private TextCommandResult HandleChunkFixCommand(TextCommandCallingArgs args)
        {
            IServerPlayer player = args.Caller.Player as IServerPlayer;
            if (player == null) return TextCommandResult.Error("This command must be run by a player");

            BlockSelection blockSel = player.CurrentBlockSelection;
            if (blockSel == null)
            {
                return TextCommandResult.Error("Look at a block to fix its chunk");
            }

            BlockPos pos = blockSel.Position;
            int chunkX = pos.X / CHUNK_SIZE;
            int chunkZ = pos.Z / CHUNK_SIZE;
            long chunkKey = DevastatedChunk.MakeChunkKey(chunkX, chunkZ);

            if (!devastatedChunks.TryGetValue(chunkKey, out var chunk))
            {
                return TextCommandResult.Error($"Chunk at ({chunkX}, {chunkZ}) is not marked as devastated");
            }

            // Force re-initialize and reset repair state
            int oldFrontierCount = chunk.DevastationFrontier?.Count ?? 0;
            bool wasFullyDevastated = chunk.IsFullyDevastated;
            chunk.FrontierInitialized = false;
            chunk.IsFullyDevastated = false;
            chunk.IsUnrepairable = false; // Reset unrepairable flag
            chunk.RepairAttemptCount = 0;
            chunk.ConsecutiveEmptyFrontierChecks = 0;
            chunk.DevastationFrontier = new List<BlockPos>(); // Clear existing frontier

            // First try the standard initialization
            InitializeChunkFrontier(chunk);
            int afterInitCount = chunk.DevastationFrontier?.Count ?? 0;

            // If frontier is still empty, try the thorough scan
            bool usedThoroughScan = false;
            if (afterInitCount == 0)
            {
                usedThoroughScan = true;
                bool foundConvertible = TryFindRemainingConvertibleBlocks(chunk);
                if (!foundConvertible)
                {
                    // Truly no convertible blocks - mark as done
                    chunk.IsFullyDevastated = true;
                }
            }

            int newFrontierCount = chunk.DevastationFrontier?.Count ?? 0;
            string scanMethod = usedThoroughScan ? " (used thorough scan)" : "";
            string statusChange = wasFullyDevastated ? $", was marked fully devastated: now {(chunk.IsFullyDevastated ? "still done" : "RESUMED")}" : "";
            return TextCommandResult.Success($"Fixed chunk ({chunkX}, {chunkZ}): frontier {oldFrontierCount} to {newFrontierCount} blocks{scanMethod}{statusChange}");
        }

        private TextCommandResult HandleChunkUnrepairableCommand(TextCommandCallingArgs args, string value)
        {
            if (value == "list" || string.IsNullOrEmpty(value))
            {
                var unrepairableChunks = devastatedChunks.Values.Where(c => c.IsUnrepairable).ToList();
                if (unrepairableChunks.Count == 0)
                {
                    return TextCommandResult.Success("No unrepairable chunks found");
                }

                var lines = new List<string> { $"=== Unrepairable Chunks ({unrepairableChunks.Count}) ===" };
                foreach (var chunk in unrepairableChunks.Take(20))
                {
                    lines.Add($"  ({chunk.ChunkX}, {chunk.ChunkZ}): {chunk.BlocksDevastated} blocks, {chunk.RepairAttemptCount} repair attempts");
                }
                if (unrepairableChunks.Count > 20)
                {
                    lines.Add($"  ... and {unrepairableChunks.Count - 20} more");
                }
                return SendChatLines(args, lines, "Unrepairable chunks list sent to chat");
            }
            else if (value == "clear")
            {
                int count = 0;
                foreach (var chunk in devastatedChunks.Values.Where(c => c.IsUnrepairable))
                {
                    chunk.IsUnrepairable = false;
                    chunk.RepairAttemptCount = 0;
                    chunk.ConsecutiveEmptyFrontierChecks = 0;
                    count++;
                }
                return TextCommandResult.Success($"Reset {count} unrepairable chunks - they will be retried");
            }
            else if (value == "remove")
            {
                int count = devastatedChunks.Values.Count(c => c.IsUnrepairable);
                var keysToRemove = devastatedChunks.Where(kvp => kvp.Value.IsUnrepairable).Select(kvp => kvp.Key).ToList();
                foreach (var key in keysToRemove)
                {
                    devastatedChunks.Remove(key);
                }
                return TextCommandResult.Success($"Removed {count} unrepairable chunks from tracking");
            }
            else
            {
                return TextCommandResult.Error("Usage: /dv chunk unrepairable [list|clear|remove]");
            }
        }

        private TextCommandResult HandleChunkRemoveCommand(TextCommandCallingArgs args, string value)
        {
            if (value == "all")
            {
                int count = devastatedChunks.Count;
                devastatedChunks.Clear();
                return TextCommandResult.Success($"Removed all {count} devastated chunks");
            }

            IServerPlayer player = args.Caller.Player as IServerPlayer;
            if (player == null) return TextCommandResult.Error("This command must be run by a player");

            BlockSelection blockSel = player.CurrentBlockSelection;
            if (blockSel == null)
            {
                return TextCommandResult.Error("Look at a block to remove its chunk, or use '/dv chunk remove all'");
            }

            BlockPos pos = blockSel.Position;
            int chunkX = pos.X / CHUNK_SIZE;
            int chunkZ = pos.Z / CHUNK_SIZE;
            long chunkKey = DevastatedChunk.MakeChunkKey(chunkX, chunkZ);

            if (devastatedChunks.ContainsKey(chunkKey))
            {
                devastatedChunks.Remove(chunkKey);
                return TextCommandResult.Success($"Removed devastated chunk at ({chunkX}, {chunkZ})");
            }
            else
            {
                return TextCommandResult.Error($"Chunk at ({chunkX}, {chunkZ}) is not marked as devastated");
            }
        }

        private TextCommandResult HandleChunkMarkCommand(TextCommandCallingArgs args)
        {
            IServerPlayer player = args.Caller.Player as IServerPlayer;
            if (player == null) return TextCommandResult.Error("This command must be run by a player");

            BlockSelection blockSel = player.CurrentBlockSelection;
            if (blockSel == null)
            {
                // No block selected - show help
                return SendChatLines(args, new[]
                {
                    "Chunk commands:",
                    "  /dv chunk - Mark looked-at chunk as devastated",
                    "  /dv chunk remove [all] - Remove devastation from chunk",
                    "  /dv chunk list - List all devastated chunks",
                    "  /dv chunk analyze - Detailed diagnostics for looked-at chunk",
                    "  /dv chunk fix - Force re-initialize looked-at chunk",
                    "  /dv chunk perf - Show performance stats",
                    "  /dv chunk repair - Queue all stuck chunks for repair",
                    "  /dv chunk unrepairable [list|clear|remove] - Manage unrepairable chunks",
                    "  /dv chunk spawn - Show mob spawn settings and subcommands",
                    "  /dv chunk drain [rate] - Set stability drain rate",
                    "  /dv chunk spread [on|off] - Toggle chunk spreading",
                    "  /dv chunk spreadchance [percent] - Set spread chance"
                }, "Chunk help sent to chat");
            }

            BlockPos pos = blockSel.Position.Copy();
            int chunkX = pos.X / CHUNK_SIZE;
            int chunkZ = pos.Z / CHUNK_SIZE;
            long chunkKey = DevastatedChunk.MakeChunkKey(chunkX, chunkZ);

            if (devastatedChunks.ContainsKey(chunkKey))
            {
                return TextCommandResult.Error($"Chunk at ({chunkX}, {chunkZ}) is already marked as devastated");
            }

            var newChunk = new DevastatedChunk
            {
                ChunkX = chunkX,
                ChunkZ = chunkZ,
                MarkedTime = sapi.World.Calendar.TotalHours,
                DevastationLevel = 0.0,
                IsFullyDevastated = false,
                FrontierInitialized = true,
                DevastationFrontier = new List<BlockPos> { pos }
            };

            // Devastate the starting block immediately
            Block startBlock = sapi.World.BlockAccessor.GetBlock(pos);
            if (startBlock != null && startBlock.Id != 0 && !IsAlreadyDevastated(startBlock))
            {
                if (TryGetDevastatedForm(startBlock, pos, out string devastatedBlock, out string _))
                {
                    Block newBlock = sapi.World.GetBlock(AssetLocation.Create(devastatedBlock, "game"));
                    if (newBlock != null)
                    {
                        sapi.World.BlockAccessor.SetBlock(newBlock.Id, pos);
                        newChunk.BlocksDevastated++;
                    }
                }
            }

            devastatedChunks[chunkKey] = newChunk;
            return TextCommandResult.Success($"Marked chunk at ({chunkX}, {chunkZ}) as devastated starting from {pos}. Devastation will spread in cardinal directions.");
        }

        private TextCommandResult HandleSpawnPoolCommand(TextCommandCallingArgs args)
        {
            string action = args.Parsers[0].GetValue() as string ?? "";
            string argsStr = args.Parsers[1].GetValue() as string ?? "";

            switch (action.ToLowerInvariant())
            {
                case "list":
                case "":
                    return SpawnPoolList(args);

                case "add":
                    return SpawnPoolAdd(args, argsStr);

                case "remove":
                    return SpawnPoolRemove(args, argsStr);

                case "weight":
                case "set":
                    return SpawnPoolSetWeight(args, argsStr);

                case "reload":
                case "refresh":
                    InvalidateSpawnPoolCache();
                    return TextCommandResult.Success("Spawn pool cache invalidated. Will rebuild on next spawn attempt.");

                case "clear":
                    config.ChunkSpawnEntityPool.Clear();
                    InvalidateSpawnPoolCache();
                    SaveConfig();
                    return TextCommandResult.Success("Spawn pool cleared. No entities will spawn until you add some.");

                case "reset":
                    config.ChunkSpawnEntityPool = new SpreadingDevastationConfig().ChunkSpawnEntityPool;
                    InvalidateSpawnPoolCache();
                    SaveConfig();
                    return TextCommandResult.Success($"Spawn pool reset to defaults ({config.ChunkSpawnEntityPool.Count} entities).");

                default:
                    return SendChatLines(args, new List<string>
                    {
                        "=== Spawn Pool Commands ===",
                        "  /dv spawnpool - List all entities in spawn pool",
                        "  /dv spawnpool add [entityCode] [weight] - Add entity to pool",
                        "  /dv spawnpool remove [entityCode] - Remove entity from pool",
                        "  /dv spawnpool weight [entityCode] [weight] - Set entity weight",
                        "  /dv spawnpool reload - Rebuild spawn pool cache",
                        "  /dv spawnpool clear - Clear all entities from pool",
                        "  /dv spawnpool reset - Reset pool to defaults",
                        "",
                        "Entity codes format: modid:entityname (e.g., game:drifter-corrupt)",
                        "Weight determines relative spawn chance (higher = more likely)"
                    }, "Spawn pool help sent to chat");
            }
        }

        private TextCommandResult SpawnPoolList(TextCommandCallingArgs args)
        {
            if (config.ChunkSpawnEntityPool == null || config.ChunkSpawnEntityPool.Count == 0)
            {
                return TextCommandResult.Success("Spawn pool is empty. No entities will spawn.");
            }

            var lines = new List<string> { "=== Entity Spawn Pool ===" };

            // Calculate total weight for percentage display
            int totalWeight = 0;
            foreach (var kvp in config.ChunkSpawnEntityPool)
            {
                totalWeight += kvp.Value;
            }

            // Build sorted list by weight
            var sorted = config.ChunkSpawnEntityPool.OrderByDescending(kvp => kvp.Value).ToList();

            foreach (var kvp in sorted)
            {
                double percent = totalWeight > 0 ? (double)kvp.Value / totalWeight * 100 : 0;

                // Check if entity exists
                string entityCode = kvp.Key;
                AssetLocation entityLocation;
                if (entityCode.Contains(":"))
                {
                    string[] parts = entityCode.Split(':');
                    entityLocation = new AssetLocation(parts[0], parts[1]);
                }
                else
                {
                    entityLocation = new AssetLocation("game", entityCode);
                }

                EntityProperties entityType = sapi.World.GetEntityType(entityLocation);
                string status = entityType != null ? "" : " [NOT FOUND]";

                lines.Add($"  {kvp.Key}: {kvp.Value} ({percent:F1}%){status}");
            }

            lines.Add($"Total weight: {totalWeight}");
            lines.Add($"Valid entities: {sorted.Count(kvp => sapi.World.GetEntityType(GetAssetLocation(kvp.Key)) != null)} of {sorted.Count}");

            return SendChatLines(args, lines, "Spawn pool listed");
        }

        private AssetLocation GetAssetLocation(string entityCode)
        {
            if (entityCode.Contains(":"))
            {
                string[] parts = entityCode.Split(':');
                return new AssetLocation(parts[0], parts[1]);
            }
            return new AssetLocation("game", entityCode);
        }

        private TextCommandResult SpawnPoolAdd(TextCommandCallingArgs args, string argsStr)
        {
            string[] parts = argsStr.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 1)
            {
                return TextCommandResult.Error("Usage: /dv spawnpool add [entityCode] [weight]");
            }

            string entityCode = parts[0];
            int weight = 100; // Default weight

            if (parts.Length >= 2 && int.TryParse(parts[1], out int parsedWeight))
            {
                weight = Math.Max(1, parsedWeight);
            }

            // Normalize entity code to include domain if missing
            if (!entityCode.Contains(":"))
            {
                entityCode = "game:" + entityCode;
            }

            if (config.ChunkSpawnEntityPool.ContainsKey(entityCode))
            {
                return TextCommandResult.Error($"Entity '{entityCode}' is already in the spawn pool. Use '/dv spawnpool weight' to change its weight.");
            }

            config.ChunkSpawnEntityPool[entityCode] = weight;
            InvalidateSpawnPoolCache();
            SaveConfig();

            // Check if entity exists
            EntityProperties entityType = sapi.World.GetEntityType(GetAssetLocation(entityCode));
            string warning = entityType == null ? " (WARNING: entity not found, mod may not be installed)" : "";

            return TextCommandResult.Success($"Added '{entityCode}' to spawn pool with weight {weight}{warning}");
        }

        private TextCommandResult SpawnPoolRemove(TextCommandCallingArgs args, string argsStr)
        {
            string entityCode = argsStr.Trim();
            if (string.IsNullOrEmpty(entityCode))
            {
                return TextCommandResult.Error("Usage: /dv spawnpool remove [entityCode]");
            }

            // Try with and without domain prefix
            if (!config.ChunkSpawnEntityPool.ContainsKey(entityCode))
            {
                if (!entityCode.Contains(":"))
                {
                    entityCode = "game:" + entityCode;
                }
            }

            if (!config.ChunkSpawnEntityPool.ContainsKey(entityCode))
            {
                return TextCommandResult.Error($"Entity '{entityCode}' not found in spawn pool.");
            }

            config.ChunkSpawnEntityPool.Remove(entityCode);
            InvalidateSpawnPoolCache();
            SaveConfig();

            return TextCommandResult.Success($"Removed '{entityCode}' from spawn pool.");
        }

        private TextCommandResult SpawnPoolSetWeight(TextCommandCallingArgs args, string argsStr)
        {
            string[] parts = argsStr.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                return TextCommandResult.Error("Usage: /dv spawnpool weight [entityCode] [weight]");
            }

            string entityCode = parts[0];
            if (!int.TryParse(parts[1], out int weight))
            {
                return TextCommandResult.Error("Weight must be a number.");
            }

            weight = Math.Max(1, weight);

            // Try with and without domain prefix
            if (!config.ChunkSpawnEntityPool.ContainsKey(entityCode))
            {
                if (!entityCode.Contains(":"))
                {
                    entityCode = "game:" + entityCode;
                }
            }

            if (!config.ChunkSpawnEntityPool.ContainsKey(entityCode))
            {
                return TextCommandResult.Error($"Entity '{entityCode}' not found in spawn pool. Use '/dv spawnpool add' to add it first.");
            }

            int oldWeight = config.ChunkSpawnEntityPool[entityCode];
            config.ChunkSpawnEntityPool[entityCode] = weight;
            InvalidateSpawnPoolCache();
            SaveConfig();

            return TextCommandResult.Success($"Updated '{entityCode}' weight from {oldWeight} to {weight}.");
        }

        #endregion
    }
}

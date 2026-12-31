using System.Globalization;
using System.Text.Json.Nodes;

namespace RaidAutopilot.Core.Combat;

public enum RaiseMode { SwiftcastOnly, AllowHardcast, Never }

// Where a job stands in a fight when Boss Mod only moves it.
public enum MovementStyle { Healer, Ranged, Melee, Tank }

// Builds the Boss Mod preset this plugin fights with out of Boss Mod's own two defaults, so it
// follows whatever rotations and AI helpers the installed Boss Mod version ships.
public static class PresetComposer
{
    public const string PresetName = "Raid Autopilot";
    public const string RotationsPreset = "VBM Default";
    public const string AiPreset = "VBM AI";

    public const string AutoTarget = "BossMod.Autorotation.MiscAI.AutoTarget";
    public const string TankAi = "BossMod.Autorotation.xan.TankAI";
    public const string HealerAi = "BossMod.Autorotation.xan.HealerAI";
    public const string StayCloseToTarget = "BossMod.Autorotation.MiscAI.StayCloseToTarget";
    public const string NormalMovement = "BossMod.Autorotation.MiscAI.NormalMovement";
    public const string GoToPositional = "BossMod.Autorotation.MiscAI.GoToPositional";

    public const string StanceTrack = "Stance";
    public const string PullEverythingTrack = "Everything";
    public const string Enabled = "Enabled";
    public const string Disabled = "Disabled";

    private const string NameKey = "Name";
    private const string ModulesKey = "Modules";
    private const string TrackKey = "Track";
    private const string OptionKey = "Option";
    private const string ModifierKey = "Mod";

    // Null when either source is not a preset.
    public static string? Compose(string rotationsJson, string aiJson, RaiseMode raise)
    {
        if (ModulesOf(rotationsJson) is not { } rotations || ModulesOf(aiJson) is not { } ai)
        {
            return null;
        }

        var modules = new JsonObject();
        foreach (var source in new[] { rotations, ai })
        {
            foreach (var (name, settings) in source)
            {
                modules[name] = settings?.DeepClone();
            }
        }

        // FATE targeting has no business in an instance; the stance is set per pull by the tank policy.
        SetTrack(modules, AutoTarget, "FATE", null);
        SetTrack(modules, AutoTarget, "Retarget", "Always");
        SetTrack(modules, TankAi, StanceTrack, Disabled);
        SetTrack(modules, HealerAi, "RaiseTargets", "Party");
        SetTrack(modules, HealerAi, "Raise", raise switch
        {
            RaiseMode.AllowHardcast => "Slowcast",
            RaiseMode.Never => "None",
            _ => "Swiftcast",
        });

        return new JsonObject { [NameKey] = PresetName, [ModulesKey] = modules }.ToJsonString();
    }

    // ClassJob.Role: 1 tank, 2 melee, 3 ranged (physical and magical), 4 healer. Null for anything that does not fight.
    public static MovementStyle? StyleOf(byte classJobRole) => classJobRole switch
    {
        1 => MovementStyle.Tank,
        2 => MovementStyle.Melee,
        3 => MovementStyle.Ranged,
        4 => MovementStyle.Healer,
        _ => null,
    };

    // For when another plugin plays the rotation: Boss Mod only moves the character, dodging and
    // keeping it within reach of whatever that plugin has targeted. A tank also keeps Boss Mod's tank
    // helper, taken from the AI default, because the stance is still decided here. Null when a tank's
    // helper cannot be read from that default.
    public static string? ComposeMovement(MovementStyle style, string aiJson)
    {
        var modules = new JsonObject
        {
            [StayCloseToTarget] = Settings("range", Reach(style).ToString(CultureInfo.InvariantCulture)),
            [NormalMovement] = Settings("Destination", "Pathfind"),
        };

        if (style == MovementStyle.Melee)
        {
            // Behind the boss keeps a melee out of its frontal cleaves.
            modules[GoToPositional] = Settings("Positional", "Rear");
        }
        else if (style == MovementStyle.Tank)
        {
            if (ModulesOf(aiJson)?[TankAi] is not JsonArray helper)
            {
                return null;
            }

            // The other plugin owns the global cooldown, so the helper's ranged filler stays out of it.
            modules[TankAi] = helper.DeepClone();
            SetTrack(modules, TankAi, StanceTrack, Disabled);
            SetTrack(modules, TankAi, "Ranged GCD", Disabled);
        }

        return new JsonObject { [NameKey] = PresetName, [ModulesKey] = modules }.ToJsonString();
    }

    // Yalms from the target's hitbox: melee range with a margin, or well inside casting range with room to dodge.
    private static float Reach(MovementStyle style) => style switch
    {
        MovementStyle.Healer => 20f,
        MovementStyle.Ranged => 15f,
        _ => 2.6f,
    };

    private static JsonArray Settings(string track, string option)
        => new(new JsonObject { [TrackKey] = track, [OptionKey] = option });

    private static JsonObject? ModulesOf(string json)
    {
        try
        {
            return JsonNode.Parse(json) is JsonObject preset ? preset[ModulesKey] as JsonObject : null;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    // Replaces the unmodified setting of a track; settings bound to a key modifier are the user's and stay.
    private static void SetTrack(JsonObject modules, string module, string track, string? option)
    {
        if (modules[module] is not JsonArray settings)
        {
            return;
        }

        for (var index = settings.Count - 1; index >= 0; index--)
        {
            if (settings[index] is JsonObject setting && (string?)setting[TrackKey] == track && setting[ModifierKey] is null)
            {
                settings.RemoveAt(index);
            }
        }

        if (option is not null)
        {
            settings.Add(new JsonObject { [TrackKey] = track, [OptionKey] = option });
        }
    }
}

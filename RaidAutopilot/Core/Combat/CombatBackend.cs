using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace RaidAutopilot.Core.Combat;

// Whatever plays the character during a fight: rotation, targeting, movement and mechanics.
// Boss Mod is the only one today; BossMod Reborn would be a second implementation of this.
internal interface ICombatBackend
{
    string Name { get; }

    bool Available { get; }

    // Builds whatever the backend needs for this run. False (with the reason logged) when it cannot fight.
    // With a movement style the rotation is another plugin's, and the backend only walks and dodges.
    bool Prepare(RaiseMode raise, MovementStyle? movementOnly);

    bool KnowsEnemy(uint baseId);

    void Engage();

    void SetTankStance(bool wanted);

    // Lets the backend attack enemies nobody has engaged yet.
    void SetPulling(bool wanted);

    void Disengage();
}

internal sealed class BossModBackend : ICombatBackend
{
    private const string Gate = "BossMod.";

    private readonly ICallGateSubscriber<string, string?> getPreset;
    private readonly ICallGateSubscriber<string, bool, bool> createPreset;
    private readonly ICallGateSubscriber<List<string>> getActiveList;
    private readonly ICallGateSubscriber<List<string>, bool> setActiveList;
    private readonly ICallGateSubscriber<string, bool> setActive;
    private readonly ICallGateSubscriber<bool> clearActive;
    private readonly ICallGateSubscriber<string, string, string, string, bool> addTransient;
    private readonly ICallGateSubscriber<string, string, string, bool> clearTransient;
    private readonly ICallGateSubscriber<uint, bool> hasModule;

    private List<string>? presetsBefore;
    private bool? stance;
    private bool pulling;

    public BossModBackend()
    {
        var ipc = Svc.PluginInterface;
        getPreset = ipc.GetIpcSubscriber<string, string?>(Gate + "Presets.Get");
        createPreset = ipc.GetIpcSubscriber<string, bool, bool>(Gate + "Presets.Create");
        getActiveList = ipc.GetIpcSubscriber<List<string>>(Gate + "Presets.GetActiveList");
        setActiveList = ipc.GetIpcSubscriber<List<string>, bool>(Gate + "Presets.SetActiveList");
        setActive = ipc.GetIpcSubscriber<string, bool>(Gate + "Presets.SetActive");
        clearActive = ipc.GetIpcSubscriber<bool>(Gate + "Presets.ClearActive");
        addTransient = ipc.GetIpcSubscriber<string, string, string, string, bool>(Gate + "Presets.AddTransientStrategy");
        clearTransient = ipc.GetIpcSubscriber<string, string, string, bool>(Gate + "Presets.ClearTransientStrategy");
        hasModule = ipc.GetIpcSubscriber<uint, bool>(Gate + "HasModuleByDataId");
    }

    public string Name => "Boss Mod";

    public bool Available => setActive.HasFunction && createPreset.HasFunction && getPreset.HasFunction;

    private bool Engaged => presetsBefore != null;

    public bool Prepare(RaiseMode raise, MovementStyle? movementOnly)
    {
        if (Engaged)
        {
            Disengage();
        }

        return Guard("preparing the preset", () =>
        {
            var ai = getPreset.InvokeFunc(PresetComposer.AiPreset);
            if (movementOnly is { } style)
            {
                if (ai != null && PresetComposer.ComposeMovement(style, ai) is { } movement && createPreset.InvokeFunc(movement, true))
                {
                    return true;
                }

                RunLog.Warning("Boss Mod did not accept the movement preset.");
                return false;
            }

            var rotations = getPreset.InvokeFunc(PresetComposer.RotationsPreset);
            if (rotations == null || ai == null)
            {
                RunLog.Warning($"Boss Mod's default presets ({PresetComposer.RotationsPreset}, {PresetComposer.AiPreset}) are missing; cannot build the fight preset.");
                return false;
            }

            var preset = PresetComposer.Compose(rotations, ai, raise);
            if (preset == null || !createPreset.InvokeFunc(preset, true))
            {
                RunLog.Warning("Boss Mod did not accept the fight preset.");
                return false;
            }

            return true;
        });
    }

    public bool KnowsEnemy(uint baseId) => hasModule.HasFunction && Guard("asking for a module", () => hasModule.InvokeFunc(baseId));

    public void Engage()
    {
        if (Engaged)
        {
            return;
        }

        Guard("activating the preset", () =>
        {
            var before = getActiveList.HasFunction ? getActiveList.InvokeFunc() : [];
            before.Remove(PresetComposer.PresetName);
            if (!setActive.InvokeFunc(PresetComposer.PresetName))
            {
                RunLog.Warning("Boss Mod could not activate the fight preset.");
                return false;
            }

            presetsBefore = before;
            return true;
        });
    }

    public void SetTankStance(bool wanted)
    {
        if (stance == wanted)
        {
            return;
        }

        if (Guard("setting the tank stance", () => addTransient.InvokeFunc(PresetComposer.PresetName, PresetComposer.TankAi,
                PresetComposer.StanceTrack, wanted ? PresetComposer.Enabled : PresetComposer.Disabled)))
        {
            stance = wanted;
        }
    }

    public void SetPulling(bool wanted)
    {
        if (pulling == wanted)
        {
            return;
        }

        var done = wanted
            ? Guard("allowing the pull", () => addTransient.InvokeFunc(PresetComposer.PresetName, PresetComposer.AutoTarget, PresetComposer.PullEverythingTrack, PresetComposer.Enabled))
            : Guard("ending the pull", () => clearTransient.InvokeFunc(PresetComposer.PresetName, PresetComposer.AutoTarget, PresetComposer.PullEverythingTrack));
        if (done || !wanted)
        {
            pulling = wanted;
        }
    }

    // Hands Boss Mod back the presets the player had active before the fight.
    public void Disengage()
    {
        if (!Engaged)
        {
            return;
        }

        SetPulling(false);
        if (stance != null)
        {
            Guard("clearing the tank stance", () => clearTransient.InvokeFunc(PresetComposer.PresetName, PresetComposer.TankAi, PresetComposer.StanceTrack));
            stance = null;
        }

        var before = presetsBefore!;
        presetsBefore = null;
        Guard("restoring presets", () => before.Count > 0 && setActiveList.HasFunction ? setActiveList.InvokeFunc(before) : clearActive.InvokeFunc());
    }

    private static bool Guard(string doing, Func<bool> call)
    {
        try
        {
            return call();
        }
        catch (Exception exception)
        {
            RunLog.Error(exception, $"Boss Mod failed while {doing}");
            return false;
        }
    }
}

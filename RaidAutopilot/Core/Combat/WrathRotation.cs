using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace RaidAutopilot.Core.Combat;

public enum RotationSource { BossMod, Wrath }

// Wrath Combo's auto-rotation, borrowed for a run. Wrath hands out a lease: what is set through it
// overrides the player's own Wrath settings until the lease is released, and the player can take it back.
internal sealed class WrathRotation
{
    private const string Gate = "WrathCombo.";

    // Wrath's SetResult, by value.
    private enum Result
    {
        Okay = 0,
        OkayWorking = 1,
        InvalidLease = 11,
        BlacklistedLease = 12,
        Duplicate = 13,
    }

    // Wrath's AutoRotationConfigOption, by value: only the options this plugin sets.
    private enum Option
    {
        InCombatOnly = 0,
        DpsRotationMode = 1,
        HealerRotationMode = 2,
        AutoRez = 9,
        AutoRezDpsJobs = 10,
        AutoCleanse = 11,
        OnlyAttackInCombat = 13,
        DpsAlwaysHardTarget = 19,
        HealerAlwaysHardTarget = 20,
        IgnoreRangeInBoss = 23,
        UnTargetAndDisableForPenalty = 24,
    }

    // DPSRotationMode.Highest_Max: in a boss room, the boss.
    private const int AttackHighestMaxHp = 1;

    // HealerRotationMode.Lowest_Current.
    private const int HealLowestCurrentHp = 2;

    private readonly ICallGateSubscriber<bool> ready;
    private readonly ICallGateSubscriber<string, string, Guid?> register;
    private readonly ICallGateSubscriber<Guid, bool, Result> setState;
    private readonly ICallGateSubscriber<Guid, Result> setJobReady;
    private readonly ICallGateSubscriber<Guid, int, object, Result> setOption;
    private readonly ICallGateSubscriber<Guid, object> release;

    private Guid? lease;
    private bool pulling;

    public WrathRotation()
    {
        var ipc = Svc.PluginInterface;
        ready = ipc.GetIpcSubscriber<bool>(Gate + "IPCReady");
        register = ipc.GetIpcSubscriber<string, string, Guid?>(Gate + "RegisterForLease");
        setState = ipc.GetIpcSubscriber<Guid, bool, Result>(Gate + "SetAutoRotationState");
        setJobReady = ipc.GetIpcSubscriber<Guid, Result>(Gate + "SetCurrentJobAutoRotationReady");
        setOption = ipc.GetIpcSubscriber<Guid, int, object, Result>(Gate + "SetAutoRotationConfigState");
        release = ipc.GetIpcSubscriber<Guid, object>(Gate + "ReleaseControl");
    }

    public string Name => "Wrath Combo";

    // Whether Wrath is loaded; whether it will hand over control is only known when asked, at Prepare.
    public bool Available => ready.HasFunction;

    // True once Wrath no longer honours the lease, which is what the player revoking it looks like.
    public bool Lost { get; private set; }

    // Takes the lease and sets Wrath up for a party of strangers. The rotation itself stays off until Engage.
    public bool Prepare(RaiseMode raise)
    {
        Release();
        Lost = false;
        pulling = false;
        if (!Guard("asking for control", () => (lease = register.InvokeFunc(Plugin.InternalName, Plugin.DisplayName)) != null) || lease is not { } held)
        {
            RunLog.Warning($"{Name} did not hand over its auto-rotation. It refuses for two minutes after its control was revoked by hand.");
            return false;
        }

        // The heals and the hard targets follow what AutoDuty sets when it pairs Wrath with Boss Mod's
        // movement; attacking only what is already in combat keeps this character from pulling.
        var configured = Set("pausing the rotation", () => setState.InvokeFunc(held, false))
            && Set("readying the job", () => setJobReady.InvokeFunc(held))
            && SetOption(held, Option.InCombatOnly, false)
            && SetOption(held, Option.OnlyAttackInCombat, true)
            && SetOption(held, Option.DpsRotationMode, AttackHighestMaxHp)
            && SetOption(held, Option.HealerRotationMode, HealLowestCurrentHp)
            && SetOption(held, Option.AutoRez, raise != RaiseMode.Never)
            && SetOption(held, Option.AutoRezDpsJobs, raise != RaiseMode.Never)
            && SetOption(held, Option.AutoCleanse, true)
            && SetOption(held, Option.DpsAlwaysHardTarget, true)
            && SetOption(held, Option.HealerAlwaysHardTarget, true)
            && SetOption(held, Option.IgnoreRangeInBoss, true)
            && SetOption(held, Option.UnTargetAndDisableForPenalty, true);
        if (!configured)
        {
            Release();
        }

        return configured;
    }

    public void Engage() => SetRunning(true);

    public void Pause() => SetRunning(false);

    // Lets Wrath attack enemies nobody has engaged yet, which is how a tank starts the fight.
    public void SetPulling(bool wanted)
    {
        if (lease is { } held && pulling != wanted && SetOption(held, Option.OnlyAttackInCombat, !wanted))
        {
            pulling = wanted;
        }
    }

    // Gives Wrath back to the player's own settings.
    public void Release()
    {
        if (lease is not { } held)
        {
            return;
        }

        lease = null;
        if (release.HasAction)
        {
            Guard("releasing control", () =>
            {
                release.InvokeAction(held);
                return true;
            });
        }
    }

    private void SetRunning(bool running)
    {
        if (lease is { } held)
        {
            Set(running ? "starting the rotation" : "pausing the rotation", () => setState.InvokeFunc(held, running));
        }
    }

    private bool SetOption(Guid held, Option option, object value)
        => Set($"setting {option}", () => setOption.InvokeFunc(held, (int)option, value));

    private bool Set(string doing, Func<Result> call)
    {
        Result result = default;
        if (!Guard(doing, () =>
            {
                result = call();
                return true;
            }))
        {
            return false;
        }

        if (result is Result.Okay or Result.OkayWorking or Result.Duplicate)
        {
            return true;
        }

        Lost |= result is Result.InvalidLease or Result.BlacklistedLease;
        RunLog.Warning($"{Name} refused while {doing}: {result}.");
        return false;
    }

    private bool Guard(string doing, Func<bool> call)
    {
        try
        {
            return call();
        }
        catch (Exception exception)
        {
            RunLog.Error(exception, $"{Name} failed while {doing}");
            return false;
        }
    }
}

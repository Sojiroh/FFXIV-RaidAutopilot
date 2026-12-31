using Dalamud.Game.ClientState.Conditions;
using ECommons;
using ECommons.DalamudServices;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using RaidAutopilot.Core.Run;

namespace RaidAutopilot.Core.Game;

internal enum FinderState { Unknown, Idle, Registering, Queued, Ready, Accepted, InDuty }

internal static unsafe class DutyFinder
{
    // ContentRoulette row "Duty Roulette: Normal Raids".
    public const byte NormalRaidRoulette = 17;

    private const string DutyReadyAddon = "ContentsFinderConfirm";
    private const byte DutyFinderPenalty = 0;
    private const byte InactivityPenalty = 1;

    public static bool InDuty => Svc.Condition[ConditionFlag.BoundByDuty] || Svc.Condition[ConditionFlag.BoundByDuty56];

    public static FinderState State()
    {
        var info = QueueInfo();
        if (info == null)
        {
            return FinderState.Unknown;
        }

        return info->QueueState switch
        {
            ContentsFinderQueueState.None => InDuty ? FinderState.InDuty : FinderState.Idle,
            ContentsFinderQueueState.Pending => FinderState.Registering,
            ContentsFinderQueueState.Queued => FinderState.Queued,
            ContentsFinderQueueState.Ready => FinderState.Ready,
            ContentsFinderQueueState.Accepted => FinderState.Accepted,
            ContentsFinderQueueState.InContent => FinderState.InDuty,
            _ => FinderState.Unknown,
        };
    }

    // Registers alone, synced, with normal loot rules: whatever the Duty Finder window was last left on is overridden.
    public static bool Register(QueueTarget target)
    {
        var finder = ContentsFinder.Instance();
        var info = QueueInfo();
        if (finder == null || info == null || info->QueueState != ContentsFinderQueueState.None || InDuty)
        {
            return false;
        }

        finder->IsUnrestrictedParty = false;
        finder->IsMinimalIL = false;
        finder->IsSilenceEcho = false;
        finder->IsExplorerMode = false;
        finder->IsLevelSync = false;
        finder->IsLimitedLevelingRoulette = false;
        finder->LootRules = ContentsFinder.LootRule.Normal;

        if (target.IsRoulette)
        {
            info->QueueRoulette(NormalRaidRoulette);
        }
        else
        {
            var duties = target.Duties;
            var ids = stackalloc uint[DutySet.Capacity];
            for (var index = 0; index < duties.Count; index++)
            {
                ids[index] = duties[index];
            }

            info->QueueDuties(ids, duties.Count);
        }

        return true;
    }

    public static bool Withdraw()
    {
        var info = QueueInfo();
        if (info == null)
        {
            return false;
        }

        info->CancelQueue();
        return true;
    }

    public static bool PopVisible => TryGetAddon(DutyReadyAddon, out _);

    public static bool Commence()
    {
        if (!TryGetAddon(DutyReadyAddon, out var addon))
        {
            return false;
        }

        new AddonMaster.ContentsFinderConfirm((nint)addon).Commence();
        return true;
    }

    public static int PenaltyMinutes()
    {
        var content = &UIState.Instance()->InstanceContent;
        return (int)Math.Max(content->GetPenaltyRemainingInMinutes(DutyFinderPenalty), content->GetPenaltyRemainingInMinutes(InactivityPenalty));
    }

    public static bool RouletteDoneToday() => UIState.Instance()->InstanceContent.IsRouletteComplete(NormalRaidRoulette);

    public static bool Leave()
    {
        if (!EventFramework.CanLeaveCurrentContent())
        {
            return false;
        }

        EventFramework.LeaveCurrentContent();
        return true;
    }

    internal static bool TryGetAddon(string name, out AtkUnitBase* addon)
        => GenericHelpers.TryGetAddonByName(name, out addon) && GenericHelpers.IsAddonReady(addon);

    private static ContentsFinderQueueInfo* QueueInfo()
    {
        var finder = ContentsFinder.Instance();
        return finder == null ? null : finder->GetQueueInfo();
    }
}

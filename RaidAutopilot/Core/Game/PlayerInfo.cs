using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Duties;

namespace RaidAutopilot.Core.Game;

internal static unsafe class PlayerInfo
{
    public static IPlayerCharacter? Self => Svc.Objects.LocalPlayer;

    // False through loading screens, where the character exists but nothing about it can be trusted.
    public static bool Ready
        => Self != null && !Svc.Condition[ConditionFlag.BetweenAreas] && !Svc.Condition[ConditionFlag.BetweenAreas51];

    public static bool InCutscene
        => Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent] || Svc.Condition[ConditionFlag.WatchingCutscene] || Svc.Condition[ConditionFlag.WatchingCutscene78];

    public static ulong CharacterId => PlayerState.Instance()->ContentId;

    public static RaidRole Role => Self is { } self ? PartySnapshot.RoleOf(self.ClassJob.Value.Role) : RaidRole.None;

    // Null on a job that does not fight.
    public static MovementStyle? Style => Self is { } self ? PresetComposer.StyleOf(self.ClassJob.Value.Role) : null;

    public static int ItemLevel => UIState.Instance()->CurrentItemLevel;

    public static (int Earned, int Cap) WeeklyTomestones()
        => (InventoryManager.Instance()->GetWeeklyAcquiredTomestoneCount(), InventoryManager.GetLimitedTomestoneWeeklyLimit());

    public static int ItemCount(uint itemId) => InventoryManager.Instance()->GetInventoryItemCount(itemId);

    public static bool HasStatus(uint statusId) => Self is { } self && self.StatusList.Any(status => status.StatusId == statusId);

    // Null when the Duty Finder would accept this character for the duty.
    public static LocText? CannotEnter(RaidDuty duty)
    {
        if (Self is not { } self)
        {
            return L.Entry.CharacterNotLoaded;
        }

        if (!UIState.IsInstanceContentUnlocked(duty.InstanceContentId))
        {
            return L.Entry.NotUnlocked;
        }

        if (self.Level < duty.Level)
        {
            return new LocText(L.Entry.NeedsLevel, duty.Level);
        }

        return ItemLevel < duty.ItemLevel ? new LocText(L.Entry.NeedsItemLevel, duty.ItemLevel) : null;
    }
}

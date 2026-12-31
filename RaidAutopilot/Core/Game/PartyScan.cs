using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using RaidAutopilot.Core.Combat;

namespace RaidAutopilot.Core.Game;

internal static unsafe class PartyScan
{
    // Iron Will, Defiance, Grit, Royal Guard.
    private static readonly uint[] stanceStatuses = [79, 91, 743, 1833];

    private const uint IronWill = 28;
    private const uint Defiance = 48;
    private const uint Grit = 3629;
    private const uint RoyalGuard = 16142;

    public static PartySnapshot Read()
    {
        if (PlayerInfo.Self is not { } self)
        {
            return PartySnapshot.Empty;
        }

        var members = new List<PartyMemberInfo>(8);
        foreach (var member in Svc.Party)
        {
            var role = PartySnapshot.RoleOf(member.ClassJob.ValueNullable?.Role ?? 0);
            var isSelf = member.EntityId == self.EntityId;
            if (member.GameObject is IBattleChara chara)
            {
                members.Add(new PartyMemberInfo(member.EntityId, chara.Position, role, !chara.IsDead && chara.CurrentHp > 0,
                    chara.StatusFlags.HasFlag(StatusFlags.InCombat), HasStance(chara), isSelf));
            }
            else
            {
                // Too far away to be loaded: the party list still knows where they are and whether they live.
                members.Add(new PartyMemberInfo(member.EntityId, member.Position, role, member.CurrentHP > 0, false, false, isSelf));
            }
        }

        if (members.Count == 0)
        {
            members.Add(new PartyMemberInfo(self.EntityId, self.Position, PlayerInfo.Role, !self.IsDead,
                self.StatusFlags.HasFlag(StatusFlags.InCombat), HasStance(self), true));
        }

        return new PartySnapshot(members);
    }

    public static bool SelfHasStance() => PlayerInfo.Self is { } self && HasStance(self);

    // Stance actions turn into their "Release" twin while the stance is up, so the adjusted id is the one that drops it.
    public static bool DropStance()
    {
        if (PlayerInfo.Self is not { } self || StanceAction(self.ClassJob.RowId) is not { } action)
        {
            return false;
        }

        var manager = ActionManager.Instance();
        return manager->UseAction(ActionType.Action, manager->GetAdjustedActionId(action));
    }

    private static bool HasStance(IBattleChara chara) => chara.StatusList.Any(status => stanceStatuses.Contains(status.StatusId));

    private static uint? StanceAction(uint classJob) => classJob switch
    {
        1 or 19 => IronWill,
        3 or 21 => Defiance,
        32 => Grit,
        37 => RoyalGuard,
        _ => null,
    };
}

using System.Numerics;

namespace RaidAutopilot.Core.Combat;

public enum RaidRole { None, Tank, Healer, Dps }

public readonly record struct PartyMemberInfo(
    uint EntityId,
    Vector3 Position,
    RaidRole Role,
    bool Alive,
    bool InCombat,
    bool HasTankStance,
    bool IsSelf);

public sealed class PartySnapshot(IReadOnlyList<PartyMemberInfo> members)
{
    public static readonly PartySnapshot Empty = new([]);

    public IReadOnlyList<PartyMemberInfo> Members { get; } = members;

    public bool AnyoneInCombat => Members.Any(member => member.InCombat);

    public bool OthersInCombat => Members.Any(member => !member.IsSelf && member.InCombat);

    public bool OtherTankAlive => Members.Any(member => !member.IsSelf && member.Role == RaidRole.Tank && member.Alive);

    public bool OtherTankHoldsStance => Members.Any(member => !member.IsSelf && member.Role == RaidRole.Tank && member.Alive && member.HasTankStance);

    public bool EveryoneElseDead => Members.Count > 1 && Members.All(member => member.IsSelf || !member.Alive);

    // Where the rest of the party stands; null when there is nobody else alive to stand with.
    public Vector3? Gathering()
    {
        var sum = Vector3.Zero;
        var count = 0;
        foreach (var member in Members)
        {
            if (member.IsSelf || !member.Alive)
            {
                continue;
            }

            sum += member.Position;
            count++;
        }

        return count == 0 ? null : sum / count;
    }

    public static RaidRole RoleOf(byte classJobRole) => classJobRole switch
    {
        1 => RaidRole.Tank,
        4 => RaidRole.Healer,
        2 or 3 => RaidRole.Dps,
        _ => RaidRole.None,
    };
}

namespace RaidAutopilot.Core.Run;

public enum GoalKind { DailyRoulette, WeeklyTokens, Tomestones, SpecificDuty }

public enum TomestoneSource { Roulette, Duty }

// The duties of one Duty Finder registration, which takes at most five. Kept sorted, so two
// registrations for the same duties are the same registration whatever order they were picked in.
public readonly struct DutySet : IEquatable<DutySet>
{
    public const int Capacity = 5;

    private readonly uint first;
    private readonly uint second;
    private readonly uint third;
    private readonly uint fourth;
    private readonly uint fifth;

    private DutySet(ReadOnlySpan<uint> sorted)
    {
        first = sorted.Length > 0 ? sorted[0] : 0;
        second = sorted.Length > 1 ? sorted[1] : 0;
        third = sorted.Length > 2 ? sorted[2] : 0;
        fourth = sorted.Length > 3 ? sorted[3] : 0;
        fifth = sorted.Length > 4 ? sorted[4] : 0;
    }

    // Unset ids and repeats are dropped; anything past the fifth duty is ignored.
    public static DutySet Of(params ReadOnlySpan<uint> ids)
    {
        Span<uint> kept = stackalloc uint[Capacity];
        var count = 0;
        foreach (var id in ids)
        {
            if (id == 0 || kept[..count].Contains(id))
            {
                continue;
            }

            kept[count++] = id;
            if (count == Capacity)
            {
                break;
            }
        }

        kept[..count].Sort();
        return new DutySet(kept[..count]);
    }

    public static implicit operator DutySet(uint id) => Of(id);

    public int Count => fifth != 0 ? 5 : fourth != 0 ? 4 : third != 0 ? 3 : second != 0 ? 2 : first != 0 ? 1 : 0;

    public uint this[int index] => index switch
    {
        0 => first,
        1 => second,
        2 => third,
        3 => fourth,
        4 => fifth,
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };

    public bool Equals(DutySet other)
        => first == other.first && second == other.second && third == other.third && fourth == other.fourth && fifth == other.fifth;

    public override bool Equals(object? obj) => obj is DutySet other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(first, second, third, fourth, fifth);

    public static bool operator ==(DutySet left, DutySet right) => left.Equals(right);

    public static bool operator !=(DutySet left, DutySet right) => !left.Equals(right);
}

// No duties means the Normal Raids roulette.
public readonly record struct QueueTarget(GoalKind Goal, DutySet Duties)
{
    public bool IsRoulette => Duties.Count == 0;
}

public sealed record PlanSettings(
    bool DailyRoulette,
    bool WeeklyTokens,
    bool Tomestones,
    TomestoneSource TomestoneSource,
    uint TomestoneDutyId,
    bool SpecificDuty,
    DutySet SpecificDuties,
    int SpecificRuns,
    int MaxRunsPerTokenDuty);

public sealed record PlanState(
    bool RouletteDoneToday,
    IReadOnlyList<uint> TokenDuties,
    IReadOnlySet<uint> TokenDutiesDone,
    IReadOnlyDictionary<uint, int> TokenRunsThisSession,
    int TomestonesThisWeek,
    int TomestoneWeeklyCap,
    int SpecificRunsDone,
    IReadOnlySet<QueueTarget> Blocked);

public static class RunPlanner
{
    // Goals run in a fixed order: the roulette bonus first because it also pays tomestones,
    // then the fights that still owe a token, then whatever is left of the tomestone cap.
    public static QueueTarget? Next(PlanSettings settings, PlanState state)
    {
        if (settings.DailyRoulette && !state.RouletteDoneToday)
        {
            var roulette = new QueueTarget(GoalKind.DailyRoulette, 0);
            if (!state.Blocked.Contains(roulette))
            {
                return roulette;
            }
        }

        if (settings.WeeklyTokens)
        {
            foreach (var dutyId in state.TokenDuties)
            {
                var target = new QueueTarget(GoalKind.WeeklyTokens, dutyId);
                if (state.TokenDutiesDone.Contains(dutyId) || state.Blocked.Contains(target))
                {
                    continue;
                }

                if (settings.MaxRunsPerTokenDuty > 0 && state.TokenRunsThisSession.GetValueOrDefault(dutyId) >= settings.MaxRunsPerTokenDuty)
                {
                    continue;
                }

                return target;
            }
        }

        if (settings.Tomestones && state.TomestonesThisWeek < state.TomestoneWeeklyCap)
        {
            var fromRoulette = settings.TomestoneSource == TomestoneSource.Roulette;
            var target = new QueueTarget(GoalKind.Tomestones, fromRoulette ? 0 : settings.TomestoneDutyId);
            if ((fromRoulette || settings.TomestoneDutyId != 0) && !state.Blocked.Contains(target))
            {
                return target;
            }
        }

        if (settings.SpecificDuty && settings.SpecificDuties.Count > 0 && (settings.SpecificRuns <= 0 || state.SpecificRunsDone < settings.SpecificRuns))
        {
            var target = new QueueTarget(GoalKind.SpecificDuty, settings.SpecificDuties);
            if (!state.Blocked.Contains(target))
            {
                return target;
            }
        }

        return null;
    }
}

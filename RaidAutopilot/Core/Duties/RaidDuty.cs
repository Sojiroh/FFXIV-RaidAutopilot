namespace RaidAutopilot.Core.Duties;

// Id is the ContentFinderCondition row, which is also what the Duty Finder queues by.
public sealed record RaidDuty(
    uint Id,
    string Name,
    uint TerritoryId,
    uint InstanceContentId,
    byte Level,
    ushort ItemLevel);

public sealed record RaidTier(string Name, ushort ItemLevel, IReadOnlyList<RaidDuty> Duties);

public static class RaidTiers
{
    private static readonly char[] trailingPunctuation = [' ', '-', ':'];

    // Every tier of four fights shares one item level requirement, and no two tiers share it.
    public static IReadOnlyList<RaidTier> Group(IEnumerable<RaidDuty> duties)
        => duties.GroupBy(duty => duty.ItemLevel)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var ordered = group.OrderBy(duty => duty.TerritoryId).ToList();
                return new RaidTier($"{SharedName(ordered.Select(duty => duty.Name).ToList())} · i{group.Key}", group.Key, ordered);
            })
            .ToList();

    public static RaidTier? Newest(IReadOnlyList<RaidTier> tiers) => tiers.Count == 0 ? null : tiers[^1];

    // "Eden's Gate: Resurrection" and "Eden's Gate: Descent" share "Eden's Gate".
    public static string SharedName(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return string.Empty;
        }

        var shared = names[0].Split(' ');
        var length = shared.Length;
        foreach (var name in names.Skip(1))
        {
            var words = name.Split(' ');
            length = Math.Min(length, words.Length);
            for (var index = 0; index < length; index++)
            {
                if (!string.Equals(words[index], shared[index], StringComparison.Ordinal))
                {
                    length = index;
                }
            }
        }

        while (length > 0 && (shared[length - 1] is "-" or "The" or "the"))
        {
            length--;
        }

        var result = string.Join(' ', shared.Take(length)).TrimEnd(trailingPunctuation);
        return result.Length == 0 ? names[0] : result;
    }
}

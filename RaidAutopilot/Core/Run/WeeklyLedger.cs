namespace RaidAutopilot.Core.Run;

[Serializable]
public sealed class WeekRecord
{
    public DateTime WeekStartUtc { get; set; }
    public HashSet<uint> TokenDutiesDone { get; set; } = [];
}

// Which fights have already paid their weekly token, per character. The game only shows this
// inside the duty, at the chest, so it has to be remembered between runs.
public static class WeeklyLedger
{
    private const int ResetHourUtc = 8;

    // The weekly reset is Tuesday 08:00 UTC.
    public static DateTime WeekStart(DateTime utcNow)
    {
        var shifted = utcNow.AddHours(-ResetHourUtc);
        var daysSinceTuesday = ((int)shifted.DayOfWeek - (int)DayOfWeek.Tuesday + 7) % 7;
        return DateTime.SpecifyKind(shifted.Date.AddDays(-daysSinceTuesday).AddHours(ResetHourUtc), DateTimeKind.Utc);
    }

    public static IReadOnlySet<uint> Done(Dictionary<ulong, WeekRecord> records, ulong character, DateTime utcNow)
        => records.TryGetValue(character, out var record) && record.WeekStartUtc == WeekStart(utcNow)
            ? record.TokenDutiesDone
            : new HashSet<uint>();

    // The marks come from what the chest showed, so the player can overrule them.
    public static bool Forget(Dictionary<ulong, WeekRecord> records, ulong character) => records.Remove(character);

    // True when the duty was not already marked this week.
    public static bool MarkDone(Dictionary<ulong, WeekRecord> records, ulong character, uint dutyId, DateTime utcNow)
    {
        var week = WeekStart(utcNow);
        if (!records.TryGetValue(character, out var record) || record.WeekStartUtc != week)
        {
            record = new WeekRecord { WeekStartUtc = week };
            records[character] = record;
        }

        return record.TokenDutiesDone.Add(dutyId);
    }
}

using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Duties;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Run;
using System.Numerics;
using Xunit;

namespace RaidAutopilot.Tests;

public class TankPolicyTests
{
    private static PartySnapshot Party(bool otherTankAlive = true, bool otherTankStance = false) => new(
    [
        new(1, Vector3.Zero, RaidRole.Tank, true, true, false, IsSelf: true),
        new(2, Vector3.Zero, RaidRole.Tank, otherTankAlive, true, otherTankStance, IsSelf: false),
        new(3, Vector3.Zero, RaidRole.Healer, true, true, false, IsSelf: false),
    ]);

    [Fact]
    public void YieldsToATankThatAlreadyHasStance()
        => Assert.Equal(StanceOrder.Off, new TankPolicy().Decide(TankMode.Auto, Party(otherTankStance: true), 0));

    [Fact]
    public void WaitsOutTheGraceBeforeTakingTheBoss()
    {
        var policy = new TankPolicy(graceSeconds: 4);

        Assert.Equal(StanceOrder.Keep, policy.Decide(TankMode.Auto, Party(), 1));
        Assert.Equal(StanceOrder.On, policy.Decide(TankMode.Auto, Party(), 4));
    }

    [Fact]
    public void TakesTheBossAtOnceWhenTheOtherTankIsDead()
        => Assert.Equal(StanceOrder.On, new TankPolicy().Decide(TankMode.Auto, Party(otherTankAlive: false), 0));

    [Fact]
    public void KeepsTheBossWhenASecondStanceShowsUpLate()
    {
        var policy = new TankPolicy(graceSeconds: 4);
        policy.Decide(TankMode.Auto, Party(), 5);

        Assert.Equal(StanceOrder.On, policy.Decide(TankMode.Auto, Party(otherTankStance: true), 6));
    }

    [Fact]
    public void ANewPullStartsUndecided()
    {
        var policy = new TankPolicy(graceSeconds: 4);
        policy.Decide(TankMode.Auto, Party(), 5);
        policy.PullEnded();

        Assert.Equal(StanceOrder.Off, policy.Decide(TankMode.Auto, Party(otherTankStance: true), 0));
    }

    [Fact]
    public void ForcedModesIgnoreTheOtherTank()
    {
        Assert.Equal(StanceOrder.On, new TankPolicy().Decide(TankMode.MainTank, Party(otherTankStance: true), 0));
        Assert.Equal(StanceOrder.Off, new TankPolicy().Decide(TankMode.OffTank, Party(otherTankAlive: false), 60));
    }
}

public class PartySnapshotTests
{
    [Fact]
    public void GatheringIsWhereTheLivingOthersStand()
    {
        var party = new PartySnapshot(
        [
            new(1, new Vector3(100, 0, 100), RaidRole.Dps, true, false, false, IsSelf: true),
            new(2, new Vector3(0, 0, 0), RaidRole.Tank, true, false, false, IsSelf: false),
            new(3, new Vector3(10, 0, 0), RaidRole.Healer, true, false, false, IsSelf: false),
            new(4, new Vector3(500, 0, 500), RaidRole.Dps, false, false, false, IsSelf: false),
        ]);

        Assert.Equal(new Vector3(5, 0, 0), party.Gathering());
    }

    [Fact]
    public void ThereIsNowhereToGatherWhenEveryoneElseIsDead()
    {
        var party = new PartySnapshot(
        [
            new(1, Vector3.Zero, RaidRole.Dps, true, false, false, IsSelf: true),
            new(2, Vector3.One, RaidRole.Tank, false, false, false, IsSelf: false),
        ]);

        Assert.Null(party.Gathering());
        Assert.True(party.EveryoneElseDead);
    }

    [Theory]
    [InlineData(1, RaidRole.Tank)]
    [InlineData(2, RaidRole.Dps)]
    [InlineData(3, RaidRole.Dps)]
    [InlineData(4, RaidRole.Healer)]
    [InlineData(0, RaidRole.None)]
    public void ClassJobRolesMapToRaidRoles(byte classJobRole, RaidRole expected)
        => Assert.Equal(expected, PartySnapshot.RoleOf(classJobRole));
}

public class LootPolicyTests
{
    [Theory]
    [InlineData(LootChoice.NeedIfPossible, true, true, RollAction.Need)]
    [InlineData(LootChoice.NeedIfPossible, false, true, RollAction.Greed)]
    [InlineData(LootChoice.NeedIfPossible, false, false, RollAction.Pass)]
    [InlineData(LootChoice.Greed, true, true, RollAction.Greed)]
    [InlineData(LootChoice.Greed, false, false, RollAction.Pass)]
    [InlineData(LootChoice.Pass, true, true, RollAction.Pass)]
    [InlineData(LootChoice.Leave, true, true, RollAction.None)]
    public void RollsWhatTheChoiceAndTheItemAllow(LootChoice choice, bool canNeed, bool canGreed, RollAction expected)
        => Assert.Equal(expected, LootPolicy.Decide(choice, canNeed, canGreed));
}

public class QueueAttemptsTests
{
    [Fact]
    public void ResendsOnlyAfterTheConfirmWindowAndGivesUpAfterThreeTries()
    {
        var attempts = new QueueAttempts(maxAttempts: 3, confirmMs: 10_000);
        long now = 0;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Equal(QueueStep.Send, attempts.Next(queueIdle: true, now));
            attempts.Sent(now);
            Assert.Equal(QueueStep.Wait, attempts.Next(queueIdle: true, now + 9_999));
            now += 10_000;
        }

        Assert.Equal(QueueStep.GiveUp, attempts.Next(queueIdle: true, now));
    }

    [Fact]
    public void ARegistrationThatTookStartsTheCountOver()
    {
        var attempts = new QueueAttempts(maxAttempts: 1, confirmMs: 10_000);
        attempts.Sent(0);

        Assert.Equal(QueueStep.Wait, attempts.Next(queueIdle: false, 5_000));
        Assert.Equal(QueueStep.Send, attempts.Next(queueIdle: true, 6_000));
    }
}

public class PartyLineTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    public void NothingTypedMeansNothingSaid(string? text) => Assert.Null(PartyLine.Command(text));

    [Fact]
    public void TheTextGoesToPartyChatOnOneLine()
        => Assert.Equal("/p Hello! o/", PartyLine.Command("  Hello!\r\no/ "));

    [Fact]
    public void TextThatLooksLikeACommandIsStillOnlySaid()
        => Assert.Equal("/p /logout", PartyLine.Command("/logout"));

    [Fact]
    public void ALongLineIsCutToWhatTheGameAccepts()
    {
        var command = PartyLine.Command(new string('あ', 400))!;

        Assert.StartsWith("/p あ", command);
        Assert.InRange(System.Text.Encoding.UTF8.GetByteCount(command), 400, 500);
    }

    [Fact]
    public void ACutNeverSplitsACharacterInTwo()
    {
        var bytes = PartyLine.Command(string.Concat(Enumerable.Repeat("😀", 150)))!;
        var length = PartyLine.Command("a" + string.Concat(Enumerable.Repeat("😀", 150)))!;

        Assert.False(char.IsHighSurrogate(bytes[^1]));
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(bytes) <= 500);
        Assert.False(char.IsHighSurrogate(length[^1]));
    }
}

public class DutySetTests
{
    private static uint[] Ids(DutySet set) => [.. Enumerable.Range(0, set.Count).Select(index => set[index])];

    [Fact]
    public void KeepsAtMostFiveDutiesAndDropsRepeatsAndBlanks()
        => Assert.Equal([3u, 5u, 7u, 8u, 9u], Ids(DutySet.Of(9, 0, 7, 7, 5, 3, 8, 1)));

    [Fact]
    public void TheSameDutiesInAnotherOrderAreTheSameRegistration()
    {
        Assert.Equal(DutySet.Of(1068, 985, 112), DutySet.Of(112, 1068, 985));
        Assert.Equal(DutySet.Of(1068, 985, 112).GetHashCode(), DutySet.Of(112, 1068, 985).GetHashCode());
        Assert.NotEqual(DutySet.Of(1068, 985), DutySet.Of(1068, 985, 112));
    }

    [Fact]
    public void NoDutyAtAllIsTheRoulette()
    {
        Assert.True(new QueueTarget(GoalKind.Tomestones, 0).IsRoulette);
        Assert.False(new QueueTarget(GoalKind.Tomestones, 985).IsRoulette);
        Assert.Equal(0, DutySet.Of().Count);
    }
}

public class WeeklyLedgerTests
{
    private const ulong Character = 42;

    [Theory]
    [InlineData("2026-12-29T07:59:59Z", "2026-12-22T08:00:00Z")]
    [InlineData("2026-12-29T08:00:00Z", "2026-12-29T08:00:00Z")]
    [InlineData("2026-12-31T23:00:00Z", "2026-12-29T08:00:00Z")]
    [InlineData("2027-01-04T12:00:00Z", "2026-12-29T08:00:00Z")]
    public void TheWeekStartsTuesdayEightUtc(string now, string expected)
        => Assert.Equal(Utc(expected), WeeklyLedger.WeekStart(Utc(now)));

    [Fact]
    public void ATokenCountsForItsCharacterAndItsWeekOnly()
    {
        var records = new Dictionary<ulong, WeekRecord>();
        var thisWeek = Utc("2026-12-30T12:00:00Z");

        Assert.True(WeeklyLedger.MarkDone(records, Character, 1068, thisWeek));
        Assert.False(WeeklyLedger.MarkDone(records, Character, 1068, thisWeek));
        Assert.Contains(1068u, WeeklyLedger.Done(records, Character, thisWeek));
        Assert.Empty(WeeklyLedger.Done(records, Character + 1, thisWeek));
        Assert.Empty(WeeklyLedger.Done(records, Character, Utc("2027-01-05T08:00:00Z")));
    }

    [Fact]
    public void MarkingInANewWeekDropsLastWeeksTokens()
    {
        var records = new Dictionary<ulong, WeekRecord>();
        WeeklyLedger.MarkDone(records, Character, 1068, Utc("2026-12-30T12:00:00Z"));
        var nextWeek = Utc("2027-01-06T12:00:00Z");
        WeeklyLedger.MarkDone(records, Character, 1070, nextWeek);

        Assert.Equal([1070u], WeeklyLedger.Done(records, Character, nextWeek));
    }

    [Fact]
    public void ForgettingClearsOnlyThatCharacter()
    {
        var records = new Dictionary<ulong, WeekRecord>();
        var now = Utc("2026-12-30T12:00:00Z");
        WeeklyLedger.MarkDone(records, Character, 1068, now);
        WeeklyLedger.MarkDone(records, Character + 1, 1070, now);

        Assert.True(WeeklyLedger.Forget(records, Character));
        Assert.Empty(WeeklyLedger.Done(records, Character, now));
        Assert.Equal([1070u], WeeklyLedger.Done(records, Character + 1, now));
    }

    private static DateTime Utc(string text) => DateTime.Parse(text, null, System.Globalization.DateTimeStyles.AdjustToUniversal);
}

public class RaidTiersTests
{
    private static RaidDuty Duty(uint territory, string name, ushort itemLevel) => new(territory, name, territory, territory, 100, itemLevel);

    [Fact]
    public void FightsGroupByItemLevelOldestFirstAndInFightOrder()
    {
        var tiers = RaidTiers.Group(
        [
            Duty(1322, "AAC Heavyweight M2", 745),
            Duty(850, "Eden's Gate: Descent", 425),
            Duty(1320, "AAC Heavyweight M1", 745),
            Duty(849, "Eden's Gate: Resurrection", 425),
        ]);

        Assert.Equal(["Eden's Gate · i425", "AAC Heavyweight · i745"], tiers.Select(tier => tier.Name));
        Assert.Equal([1320u, 1322u], tiers[1].Duties.Select(duty => duty.Id));
        Assert.Same(tiers[1], RaidTiers.Newest(tiers));
    }

    [Theory]
    [InlineData("Alexander", "Alexander - The Fist of the Father", "Alexander - The Cuff of the Father")]
    [InlineData("Asphodelos", "Asphodelos: The First Circle", "Asphodelos: The Second Circle")]
    [InlineData("Deltascape", "Deltascape V1.0", "Deltascape V2.0")]
    [InlineData("AAC Light-heavyweight", "AAC Light-heavyweight M1", "AAC Light-heavyweight M2")]
    public void ATierIsNamedByWhatItsFightsShare(string expected, string first, string second)
        => Assert.Equal(expected, RaidTiers.SharedName([first, second]));

    [Fact]
    public void FightsWithNothingInCommonFallBackToTheFirstName()
        => Assert.Equal("Alpha", RaidTiers.SharedName(["Alpha", "Beta"]));
}

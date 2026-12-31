using RaidAutopilot.Core.Run;
using Xunit;

namespace RaidAutopilot.Tests;

public class RunPlannerTests
{
    private static readonly uint[] Tier = [1068, 1070, 1072, 1074];

    private static PlanSettings Everything(TomestoneSource source = TomestoneSource.Roulette, int specificRuns = 2, int maxTokenRuns = 4)
        => new(DailyRoulette: true, WeeklyTokens: true, Tomestones: true, source, TomestoneDutyId: 985,
            SpecificDuty: true, SpecificDuties: 112, specificRuns, maxTokenRuns);

    private static PlanState State(
        bool rouletteDone = false,
        uint[]? tokensDone = null,
        Dictionary<uint, int>? tokenRuns = null,
        int tomestones = 0,
        int cap = 450,
        int specificDone = 0,
        QueueTarget[]? blocked = null)
        => new(rouletteDone, Tier, new HashSet<uint>(tokensDone ?? []), tokenRuns ?? [], tomestones, cap, specificDone,
            new HashSet<QueueTarget>(blocked ?? []));

    [Fact]
    public void RouletteBonusComesFirst()
        => Assert.Equal(new QueueTarget(GoalKind.DailyRoulette, 0), RunPlanner.Next(Everything(), State()));

    [Fact]
    public void TokensFollowTheRouletteInFightOrder()
    {
        Assert.Equal(new QueueTarget(GoalKind.WeeklyTokens, 1068), RunPlanner.Next(Everything(), State(rouletteDone: true)));
        Assert.Equal(new QueueTarget(GoalKind.WeeklyTokens, 1072),
            RunPlanner.Next(Everything(), State(rouletteDone: true, tokensDone: [1068, 1070])));
    }

    [Fact]
    public void AFightThatKeepsLosingTheRollIsGivenUpOn()
    {
        var state = State(rouletteDone: true, tokenRuns: new() { [1068] = 4 });

        Assert.Equal(new QueueTarget(GoalKind.WeeklyTokens, 1070), RunPlanner.Next(Everything(), state));
        Assert.Equal(new QueueTarget(GoalKind.WeeklyTokens, 1068), RunPlanner.Next(Everything(maxTokenRuns: 0), state));
    }

    [Fact]
    public void TomestonesRunUntilTheCapFromTheChosenSource()
    {
        var tokensDone = State(rouletteDone: true, tokensDone: Tier, tomestones: 440);

        Assert.Equal(new QueueTarget(GoalKind.Tomestones, 0), RunPlanner.Next(Everything(), tokensDone));
        Assert.Equal(new QueueTarget(GoalKind.Tomestones, 985), RunPlanner.Next(Everything(TomestoneSource.Duty), tokensDone));
    }

    [Fact]
    public void ACappedOrAbsentTomestoneIsNotFarmed()
    {
        var capped = State(rouletteDone: true, tokensDone: Tier, tomestones: 450);
        var noLimitedTomestone = State(rouletteDone: true, tokensDone: Tier, cap: 0);

        Assert.Equal(GoalKind.SpecificDuty, RunPlanner.Next(Everything(), capped)!.Value.Goal);
        Assert.Equal(GoalKind.SpecificDuty, RunPlanner.Next(Everything(), noLimitedTomestone)!.Value.Goal);
    }

    [Fact]
    public void TheChosenDutyStopsAtItsRunCountAndZeroMeansForever()
    {
        var rest = State(rouletteDone: true, tokensDone: Tier, tomestones: 450, specificDone: 2);

        Assert.Null(RunPlanner.Next(Everything(specificRuns: 2), rest));
        Assert.Equal(new QueueTarget(GoalKind.SpecificDuty, 112), RunPlanner.Next(Everything(specificRuns: 0), rest));
    }

    [Fact]
    public void SeveralChosenDutiesAreOneRegistration()
    {
        var rest = State(rouletteDone: true, tokensDone: Tier, tomestones: 450);
        var three = Everything() with { SpecificDuties = DutySet.Of(1320, 112, 985) };

        var target = RunPlanner.Next(three, rest)!.Value;

        Assert.Equal(GoalKind.SpecificDuty, target.Goal);
        Assert.Equal([112u, 985u, 1320u], Enumerable.Range(0, target.Duties.Count).Select(index => target.Duties[index]));
        Assert.Null(RunPlanner.Next(three, rest with { Blocked = new HashSet<QueueTarget> { new(GoalKind.SpecificDuty, DutySet.Of(985, 1320, 112)) } }));
    }

    [Fact]
    public void TheChosenDutyGoalWithNoDutyPickedIsSkipped()
    {
        var rest = State(rouletteDone: true, tokensDone: Tier, tomestones: 450);

        Assert.Null(RunPlanner.Next(Everything() with { SpecificDuties = default }, rest));
    }

    [Fact]
    public void WhatTheDutyFinderRefusedIsSkippedNotRetried()
    {
        var state = State(blocked: [new(GoalKind.DailyRoulette, 0), new(GoalKind.WeeklyTokens, 1068)]);

        Assert.Equal(new QueueTarget(GoalKind.WeeklyTokens, 1070), RunPlanner.Next(Everything(), state));
    }

    [Fact]
    public void OnlyTheTickedGoalsRun()
    {
        var onlyTomestones = new PlanSettings(false, false, true, TomestoneSource.Roulette, 0, false, default, 1, 4);

        Assert.Equal(new QueueTarget(GoalKind.Tomestones, 0), RunPlanner.Next(onlyTomestones, State()));
        Assert.Null(RunPlanner.Next(onlyTomestones, State(tomestones: 450)));
    }

    [Fact]
    public void ATomestoneDutyThatWasNeverPickedIsNotQueued()
    {
        var noDuty = new PlanSettings(false, false, true, TomestoneSource.Duty, 0, false, default, 1, 4);

        Assert.Null(RunPlanner.Next(noDuty, State()));
    }
}

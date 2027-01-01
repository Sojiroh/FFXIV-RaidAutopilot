using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.DutyState;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Duties;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Ipc;
using System.Numerics;

namespace RaidAutopilot.Core.Run;

internal enum RunPhase { Idle, Planning, Registering, Queued, Prepull, Fighting, Looting, Leaving }

// One run of the plan: pick what to queue for, get in, fight, take the loot, leave, repeat.
internal sealed class RunController : IDisposable
{
    private const int TickMs = 200;
    private const int CombatLingerMs = 3_000;
    private const int ChestOpenAfterMs = 6_000;
    private const int ChestWaitMs = 45_000;
    private const int NoLootWaitMs = 15_000;
    private const int ChestRetryMs = 3_000;
    private const int LeaveRetryMs = 5_000;
    private const int StanceDropRetryMs = 2_500;
    private const int RouteRetryMs = 2_000;
    private const int PullGiveUpMs = 20_000;
    private const string RouletteName = "the Normal Raids roulette";
    // The chest's own timer is five minutes; once every roll is in, the item lands within moments.
    private const int TokenWatchOpenMs = 330_000;
    private const int TokenWatchPaidMs = 10_000;

    // Start walking when further than the first number from the party, stop inside the second.
    private const float RegroupFightFrom = 30f;
    private const float RegroupFightTo = 15f;
    private const float RegroupIdleFrom = 15f;
    private const float RegroupIdleTo = 5f;
    private const float RouteStaleDistance = 10f;
    private const float ChestReach = 2.5f;
    private const float PullGatherRange = 30f;

    // Baseline: how many of each weekly-limited item the character held when the chest first showed it.
    private sealed record TokenWatch(uint DutyId, Dictionary<uint, int> Baseline, long ExpiresAt);

    private readonly Configuration config;
    private readonly ICombatBackend backend;
    private readonly WrathRotation wrath;
    private readonly Navigator navigator;
    private readonly Random random = new();
    private readonly QueueAttempts attempts = new();
    private readonly TankPolicy tank = new();
    private readonly HashSet<QueueTarget> blocked = [];
    private readonly Dictionary<uint, int> tokenRuns = [];
    private readonly HashSet<uint> leftForPlayer = [];
    private readonly Dictionary<uint, int> weeklyBaseline = [];

    // What the planner asked for; Target is the part of it the character can actually enter.
    private QueueTarget planned;
    private long startedAt;
    private long nextTickAt;
    private long planAt;
    private long? commenceAt;
    private long? combatSince;
    private long lastCombatAt;
    private long pullWaitSince;
    private long nextRouteAt;
    private long nextStanceDropAt;
    private long lootSince;
    private long nextRollAt;
    private long nextChestAt;
    private long? rolledAllAt;
    private long leaveAt;
    private long? greetAt;
    private long? goodbyeAt;
    private long nextLeaveAt;
    private bool dutyCompleted;
    private bool engaged;

    // Set at Start: Wrath plays the rotation for this run and Boss Mod only moves the character.
    private bool wrathPlays;
    private bool pulling;
    private bool encounterChecked;
    private bool lootSeen;
    private bool weeklyRollable;
    private string lootDump = string.Empty;
    private string cofferDump = string.Empty;
    private int specificRuns;
    private TokenWatch? tokenWatch;

    public RunController(Configuration config, ICombatBackend backend, WrathRotation wrath, Navigator navigator)
    {
        this.config = config;
        this.backend = backend;
        this.wrath = wrath;
        this.navigator = navigator;
        Svc.Framework.Update += OnUpdate;
        Svc.DutyState.DutyCompleted += OnDutyCompleted;
    }

    public bool Running { get; private set; }
    public bool StopAfterDuty { get; set; }
    public RunPhase Phase { get; private set; }
    // One line on what the run is doing, or on why it is not running, in the window's language.
    public string Status { get; private set; } = string.Empty;
    public QueueTarget? Target { get; private set; }
    public RaidDuty? Duty { get; private set; }
    public int RunsCompleted { get; private set; }

    // Why the last run ended; null until a run has ended.
    public string? LastStop { get; private set; }
    public TimeSpan Elapsed => Running ? TimeSpan.FromMilliseconds(Environment.TickCount64 - startedAt) : TimeSpan.Zero;

    public void Dispose()
    {
        Svc.Framework.Update -= OnUpdate;
        Svc.DutyState.DutyCompleted -= OnDutyCompleted;
        if (Running)
        {
            Stop(L.Stop.Unloaded, withdraw: false);
        }
    }

    // Null when a run can start.
    public LocText? StartBlocker()
    {
        if (!backend.Available)
        {
            return new LocText(L.Blocker.NotInstalled, backend.Name);
        }

        if (WantsWrath && !wrath.Available)
        {
            return new LocText(L.Blocker.NotInstalled, wrath.Name);
        }

        if (!navigator.Available)
        {
            return new LocText(L.Blocker.NotInstalled, Navigator.Name);
        }

        if (!PlayerInfo.Ready)
        {
            return L.Blocker.CharacterNotLoaded;
        }

        if (PlayerInfo.Role == RaidRole.None)
        {
            return L.Blocker.NeedCombatJob;
        }

        if (config is { DailyRoulette: false, WeeklyTokens: false, Tomestones: false, SpecificDuty: false })
        {
            return L.Blocker.NoGoal;
        }

        return DutyFinder.InDuty && DutyCatalog.ByTerritory(Svc.ClientState.TerritoryType) == null ? L.Blocker.NotNormalRaid : null;
    }

    public void Start()
    {
        if (Running)
        {
            return;
        }

        if (StartBlocker() is { } blocker)
        {
            RunLog.Warning($"Cannot start: {blocker.English}.");
            Status = blocker.Shown;
            return;
        }

        wrathPlays = WantsWrath;
        if (!backend.Prepare(config.RaiseMode, wrathPlays ? PlayerInfo.Style : null))
        {
            Status = Loc.T(L.Status.NotPrepared, backend.Name);
            return;
        }

        if (wrathPlays && !wrath.Prepare(config.RaiseMode))
        {
            Status = Loc.T(L.Status.NoHandover, wrath.Name);
            return;
        }

        blocked.Clear();
        tokenRuns.Clear();
        attempts.Reset();
        specificRuns = 0;
        RunsCompleted = 0;
        StopAfterDuty = false;
        Target = null;
        Duty = null;
        planAt = 0;
        startedAt = Environment.TickCount64;
        Running = true;
        Phase = RunPhase.Planning;
        RunLog.Info($"Run started as {PlayerInfo.Role} ({PlayerInfo.Self!.ClassJob.Value.Abbreviation.ExtractText()}, item level {PlayerInfo.ItemLevel}), rotation by {(wrathPlays ? wrath.Name : backend.Name)}.");
    }

    private bool WantsWrath => config.Rotation == RotationSource.Wrath && PlayerInfo.Style != null;

    public void Stop(LocText reason, bool withdraw = true)
    {
        if (!Running)
        {
            return;
        }

        Running = false;
        Disengage();
        wrath.Release();
        navigator.Stop();
        if (withdraw && config.WithdrawOnStop && DutyFinder.State() is FinderState.Registering or FinderState.Queued)
        {
            DutyFinder.Withdraw();
        }

        Phase = RunPhase.Idle;
        Status = reason.Shown;
        LastStop = Status;
        Target = null;
        RunLog.Info($"Run stopped: {reason.English}. Duties completed: {RunsCompleted}.");
    }

    private void OnDutyCompleted(IDutyStateEventArgs args) => dutyCompleted = true;

    private void OnUpdate(IFramework framework)
    {
        var now = Environment.TickCount64;
        if (now < nextTickAt)
        {
            return;
        }

        nextTickAt = now + TickMs;
        try
        {
            WatchToken(now);
            if (Running)
            {
                Tick(now);
            }
        }
        catch (Exception exception)
        {
            RunLog.Error(exception, "The run hit an unexpected error");
            Stop(L.Stop.Error);
        }
    }

    private void Tick(long now)
    {
        if (!PlayerInfo.Ready)
        {
            return;
        }

        // A run with nobody at the keyboard is still a character that is playing.
        GameActivity.MarkInput();

        var inDuty = DutyFinder.InDuty;
        if (inDuty && Phase < RunPhase.Prepull)
        {
            EnterDuty(now);
        }
        else if (!inDuty && Phase >= RunPhase.Prepull)
        {
            ExitDuty(now);
        }

        if (!Running)
        {
            return;
        }

        switch (Phase)
        {
            case RunPhase.Planning:
                Plan(now);
                break;
            case RunPhase.Registering:
                Register(now);
                break;
            case RunPhase.Queued:
                AwaitPop(now);
                break;
            case RunPhase.Prepull or RunPhase.Fighting:
                Fight(now);
                break;
            case RunPhase.Looting:
                Loot(now);
                break;
            case RunPhase.Leaving:
                Leave(now);
                break;
        }
    }

    private void Plan(long now)
    {
        if (StopAfterDuty)
        {
            Stop(L.Stop.AfterDuty);
            return;
        }

        if (now < planAt)
        {
            Status = Loc.T(L.Status.NextQueue, (planAt - now + 999) / 1000);
            return;
        }

        if (config.WeeklyTokens && tokenWatch != null)
        {
            Status = Loc.T(L.Status.ChestPayout);
            return;
        }

        if (DutyFinder.PenaltyMinutes() is > 0 and var penalty)
        {
            Stop(new LocText(L.Stop.Penalty, penalty));
            return;
        }

        if (PlayerInfo.Role == RaidRole.None)
        {
            Stop(L.Stop.NotCombatJob);
            return;
        }

        while (true)
        {
            var target = RunPlanner.Next(config.Plan(), ReadPlanState());
            if (target is not { } next)
            {
                Stop(blocked.Count > 0 ? L.Stop.NothingLeft : L.Stop.AllGoalsMet);
                return;
            }

            var open = Enterable(next.Duties);
            if (!next.IsRoulette && open.Count == 0)
            {
                blocked.Add(next);
                continue;
            }

            planned = next;
            Target = next with { Duties = open };
            attempts.Reset();
            Phase = RunPhase.Registering;
            RunLog.Info($"Next: {Names(open)} ({next.Goal}).");
            return;
        }
    }

    // Duties the character cannot enter are left out of the registration; the rest still queue together.
    private static DutySet Enterable(DutySet duties)
    {
        Span<uint> open = stackalloc uint[DutySet.Capacity];
        var count = 0;
        for (var index = 0; index < duties.Count; index++)
        {
            if (DutyCatalog.ById(duties[index]) is not { } duty)
            {
                continue;
            }

            if (PlayerInfo.CannotEnter(duty) is { } reason)
            {
                RunLog.Warning($"Leaving out {duty.Name}: {reason.English}.");
                continue;
            }

            open[count++] = duty.Id;
        }

        return DutySet.Of(open[..count]);
    }

    private PlanState ReadPlanState()
    {
        var (earned, cap) = PlayerInfo.WeeklyTomestones();
        var newest = RaidTiers.Newest(DutyCatalog.Tiers);
        return new PlanState(
            DutyFinder.RouletteDoneToday(),
            newest?.Duties.Select(duty => duty.Id).ToList() ?? [],
            WeeklyLedger.Done(config.Weeks, PlayerInfo.CharacterId, DateTime.UtcNow),
            tokenRuns,
            earned,
            cap,
            specificRuns,
            blocked);
    }

    private void Register(long now)
    {
        var finder = DutyFinder.State();
        if (finder is FinderState.Queued or FinderState.Ready or FinderState.Accepted)
        {
            Phase = RunPhase.Queued;
            commenceAt = null;
            return;
        }

        var target = Target!.Value;
        switch (attempts.Next(finder == FinderState.Idle, now))
        {
            case QueueStep.Send:
                if (DutyFinder.Register(target))
                {
                    attempts.Sent(now);
                }

                Status = Loc.T(L.Status.Registering, Describe(target));
                break;
            case QueueStep.GiveUp:
                RunLog.Warning($"The Duty Finder would not register for {Names(target.Duties)}; skipping it for this run.");
                blocked.Add(planned);
                Phase = RunPhase.Planning;
                break;
            default:
                Status = Loc.T(L.Status.Registering, Describe(target));
                break;
        }
    }

    private void AwaitPop(long now)
    {
        if (DutyFinder.State() == FinderState.Idle)
        {
            RunLog.Info("No longer in the queue; registering again.");
            attempts.Reset();
            Phase = RunPhase.Registering;
            return;
        }

        if (!DutyFinder.PopVisible)
        {
            commenceAt = null;
            Status = Loc.T(L.Status.InQueue, Describe(Target!.Value));
            return;
        }

        // A person takes a moment to notice the pop.
        commenceAt ??= now + random.Next(1_500, 4_000);
        Status = Loc.T(L.Status.DutyReady);
        if (now >= commenceAt && DutyFinder.Commence())
        {
            commenceAt = now + 3_000;
        }
    }

    private void EnterDuty(long now)
    {
        Duty = DutyCatalog.ByTerritory(Svc.ClientState.TerritoryType);
        if (Duty == null)
        {
            Stop(L.Blocker.NotNormalRaid);
            return;
        }

        dutyCompleted = false;
        engaged = false;
        pulling = false;
        encounterChecked = false;
        combatSince = null;
        pullWaitSince = now;
        lootSeen = false;
        weeklyRollable = false;
        weeklyBaseline.Clear();
        lootDump = string.Empty;
        cofferDump = string.Empty;
        rolledAllAt = null;
        leftForPlayer.Clear();
        tank.PullEnded();

        // Only a duty this run queued into is greeted; one it was started inside has been going for a while.
        greetAt = config.GreetOnEntry && Target != null ? now + random.Next(2_500, 7_000) : null;
        goodbyeAt = null;
        Phase = RunPhase.Prepull;
        RunLog.Info($"Entered {Duty.Name}.");
    }

    private void ExitDuty(long now)
    {
        Disengage();
        navigator.Stop();
        if (dutyCompleted)
        {
            RunsCompleted++;
            if (Target is { Goal: GoalKind.SpecificDuty })
            {
                specificRuns++;
            }

            if (Duty != null && Target is { Goal: GoalKind.WeeklyTokens })
            {
                tokenRuns[Duty.Id] = tokenRuns.GetValueOrDefault(Duty.Id) + 1;
            }

            RunLog.Info($"Left {Duty?.Name} after clearing it ({RunsCompleted} this run).");
        }
        else
        {
            RunLog.Warning($"Out of {Duty?.Name} before it was cleared.");
        }

        Duty = null;
        Target = null;
        Phase = RunPhase.Planning;
        planAt = now + (random.Next(Math.Max(0, config.RequeueMinSeconds), Math.Max(config.RequeueMinSeconds, config.RequeueMaxSeconds) + 1) * 1000L);
    }

    private void Fight(long now)
    {
        if (dutyCompleted)
        {
            Disengage();
            navigator.Stop();
            RunLog.Info($"{Duty!.Name} cleared.");
            goodbyeAt = config.SayGoodbye ? now + random.Next(1_200, 3_000) : null;
            if (config.SkipLoot)
            {
                SkipLoot(now);
                return;
            }

            lootSince = now;
            nextChestAt = now + ChestOpenAfterMs;
            Phase = RunPhase.Looting;
            return;
        }

        if (PlayerInfo.InCutscene)
        {
            Status = Loc.T(L.Status.Cutscene);
            return;
        }

        Prompts.AnswerReadyCheck();
        var self = PlayerInfo.Self!;
        var party = PartyScan.Read();
        if (self.IsDead)
        {
            navigator.Stop();
            if (Prompts.AcceptRaise())
            {
                RunLog.Info("Accepted a raise.");
            }

            Status = Loc.T(L.Status.Dead);
            return;
        }

        if (greetAt is { } greeting)
        {
            if (party.AnyoneInCombat)
            {
                // The pull beat the greeting, or the fight was already on at arrival.
                greetAt = null;
            }
            else if (now >= greeting)
            {
                greetAt = null;
                if (PartyChat.Say(config.GreetingText))
                {
                    RunLog.Info("Greeted the party.");
                }
            }
        }

        if (party.AnyoneInCombat)
        {
            if (combatSince == null)
            {
                combatSince = now;
                RunLog.Info("The pull has started.");
            }

            lastCombatAt = now;
            if (wrathPlays && wrath.Lost)
            {
                Stop(new LocText(L.Stop.WrathTookBack, wrath.Name));
                return;
            }

            Engage();
            SetPulling(false);
            pulling = false;
            CheckEncounter();
            if (PlayerInfo.Role == RaidRole.Tank)
            {
                HoldOrYieldBoss(party, now);
            }

            Phase = RunPhase.Fighting;
            Status = Loc.T(L.Status.Fighting, Duty!.Name);
            Regroup(self.Position, party, RegroupFightFrom, RegroupFightTo, now);
            return;
        }

        if (combatSince != null)
        {
            if (now - lastCombatAt < CombatLingerMs)
            {
                return;
            }

            // Wipe, or the gap between two packs: hand the character back until the next pull.
            combatSince = null;
            pullWaitSince = now;
            tank.PullEnded();
            Disengage();
            Phase = RunPhase.Prepull;
        }

        if (pulling)
        {
            Status = Loc.T(L.Status.Pulling);
            if (now - pullWaitSince > PullGiveUpMs)
            {
                RunLog.Info("The pull did not start a fight; waiting again.");
                Disengage();
                pulling = false;
                pullWaitSince = now;
            }

            return;
        }

        Status = Loc.T(L.Status.WaitingPull);
        Regroup(self.Position, party, RegroupIdleFrom, RegroupIdleTo, now);
        if (ShouldPull(self.Position, party, now))
        {
            RunLog.Info($"Nobody pulled for {config.TankPullAfterSeconds}s; pulling as the tank.");
            navigator.Stop();
            Engage();
            SetPulling(true);
            pulling = true;
            pullWaitSince = now;
        }
    }

    private void Engage()
    {
        if (engaged)
        {
            return;
        }

        backend.Engage();
        if (wrathPlays)
        {
            wrath.Engage();
        }

        engaged = true;
    }

    // Hands the character back between pulls and at the end of a fight.
    private void Disengage()
    {
        backend.Disengage();
        if (wrathPlays)
        {
            wrath.SetPulling(false);
            wrath.Pause();
        }

        engaged = false;
    }

    // Whoever chooses the targets is the one that has to be told it may start the fight.
    private void SetPulling(bool wanted)
    {
        if (wrathPlays)
        {
            wrath.SetPulling(wanted);
        }
        else
        {
            backend.SetPulling(wanted);
        }
    }

    // A tank that stands still makes seven people wait, so after a while it starts the fight itself,
    // but only once the duty has begun and the whole party is alive and gathered.
    private bool ShouldPull(Vector3 position, PartySnapshot party, long now)
        => PlayerInfo.Role == RaidRole.Tank
            && config.TankPullAfterSeconds > 0
            && config.TankMode != TankMode.OffTank
            && Svc.DutyState.IsDutyStarted
            && now - pullWaitSince >= config.TankPullAfterSeconds * 1000L
            && party.Members.All(member => member.Alive && Vector3.Distance(member.Position, position) <= PullGatherRange);

    private void HoldOrYieldBoss(PartySnapshot party, long now)
    {
        var order = tank.Decide(config.TankMode, party, (now - combatSince!.Value) / 1000.0);
        if (order == StanceOrder.Keep)
        {
            return;
        }

        backend.SetTankStance(order == StanceOrder.On);
        if (order == StanceOrder.Off && PartyScan.SelfHasStance() && now >= nextStanceDropAt)
        {
            nextStanceDropAt = now + StanceDropRetryMs;
            if (PartyScan.DropStance())
            {
                RunLog.Info("Another tank holds the boss; stance dropped.");
            }
        }
    }

    private void CheckEncounter()
    {
        if (encounterChecked)
        {
            return;
        }

        var enemies = Svc.Objects.OfType<IBattleNpc>()
            .Where(npc => npc.BattleNpcKind is BattleNpcSubKind.Combatant or BattleNpcSubKind.BNpcPart && npc.IsTargetable)
            .Select(npc => npc.BaseId)
            .Distinct()
            .ToList();
        if (enemies.Count == 0)
        {
            return;
        }

        encounterChecked = true;
        if (!enemies.Any(backend.KnowsEnemy))
        {
            RunLog.Warning($"{backend.Name} has no module for this fight: staying with the party and attacking, mechanics are not handled.");
        }
    }

    // The fight itself is Boss Mod's to move through; this only brings the character back to the
    // party when it is far from it (late arrival, a room further on, a raise somewhere else).
    private void Regroup(Vector3 position, PartySnapshot party, float from, float to, long now)
    {
        if (party.Gathering() is not { } gathering)
        {
            navigator.Stop();
            return;
        }

        var distance = Vector3.Distance(position, gathering);
        if (navigator.Busy)
        {
            if (distance <= to || Vector3.Distance(navigator.Destination, gathering) > RouteStaleDistance)
            {
                navigator.Stop();
            }

            return;
        }

        if (distance > from && now >= nextRouteAt)
        {
            nextRouteAt = now + RouteRetryMs;
            navigator.MoveTo(gathering);
        }
    }

    // With the loot skipped there is nothing more this fight can give this week, so it counts as done.
    private void SkipLoot(long now)
    {
        RunLog.Info("Skipping the loot.");
        MarkTokenDone("loot skipped");
        BeginLeaving(now);
    }

    // False while the goodbye is still to be said, so nothing leaves before it.
    private bool GoodbyeSaid(long now)
    {
        if (goodbyeAt is not { } at)
        {
            return true;
        }

        if (now < at || PlayerInfo.InCutscene)
        {
            return false;
        }

        goodbyeAt = null;
        if (PartyChat.Say(config.GoodbyeText))
        {
            RunLog.Info("Said goodbye to the party.");
        }

        return true;
    }

    private void Loot(long now)
    {
        GoodbyeSaid(now);

        // The switch can be flipped while the chest is already on screen.
        if (config.SkipLoot)
        {
            SkipLoot(now);
            return;
        }

        var entries = LootRoller.Read();
        NoteLoot(entries);

        var pending = entries.Where(entry => entry.AwaitingRoll && !leftForPlayer.Contains(entry.Index)).ToList();
        if (pending.Count > 0 && LootRoller.Available)
        {
            navigator.Stop();
            Status = Loc.T(L.Status.RollingLoot);
            if (now < nextRollAt)
            {
                return;
            }

            var entry = pending[0];
            var action = LootPolicy.Decide(entry.Weekly ? config.WeeklyLoot : config.OtherLoot, entry.CanNeed, entry.CanGreed);
            if (action == RollAction.None)
            {
                leftForPlayer.Add(entry.Index);
            }
            else
            {
                LootRoller.Roll(entry.Index, action);
                RunLog.Info($"{action} on {LootRoller.ItemName(entry.ItemId)}{(entry.Weekly ? " (weekly-limited)" : string.Empty)}.");
            }

            nextRollAt = now + random.Next(700, 1_600);
            return;
        }

        // A fight can leave more than one coffer, and the party does not always open them all.
        if (now - lootSince <= ChestWaitMs && LootRoller.UnopenedChest() is { } chest)
        {
            Status = Loc.T(L.Status.OpeningChest);
            OpenChest(chest, now);
            return;
        }

        // Leaving with a roll still open forfeits it, so loot the player keeps for themselves holds the run here.
        if (entries.Any(entry => entry.AwaitingRoll))
        {
            Status = Loc.T(L.Status.LootWaiting);
            return;
        }

        if (!lootSeen && now - lootSince <= NoLootWaitMs)
        {
            Status = Loc.T(L.Status.WaitingChest);
            return;
        }

        rolledAllAt ??= now;
        if (weeklyRollable && entries.Count > 0 && !TokenArrived(weeklyBaseline) && now - rolledAllAt < config.LootSettleSeconds * 1000L)
        {
            Status = Loc.T(L.Status.WaitingRolls);
            return;
        }

        FinishLoot(now, paidOut: entries.Count == 0);
    }

    // Loot can arrive over several ticks and from several coffers, so what the chest offered is
    // collected for the whole phase and only judged when leaving.
    private void NoteLoot(List<LootEntry> entries)
    {
        foreach (var entry in entries)
        {
            lootSeen = true;
            if (!entry.Weekly)
            {
                continue;
            }

            weeklyRollable |= entry.CanNeed || entry.CanGreed;
            if (!weeklyBaseline.ContainsKey(entry.ItemId))
            {
                weeklyBaseline[entry.ItemId] = PlayerInfo.ItemCount(entry.ItemId);
            }
        }

        var loot = LootRoller.Dump();
        if (loot != lootDump)
        {
            lootDump = loot;
            RunLog.Debug($"Loot window: {(loot.Length == 0 ? "empty" : loot)}");
        }

        var coffers = LootRoller.DumpCoffers();
        if (coffers != cofferDump)
        {
            cofferDump = coffers;
            RunLog.Debug($"Coffers: {(coffers.Length == 0 ? "none" : coffers)}");
        }
    }

    private void OpenChest(IGameObject chest, long now)
    {
        if (now < nextChestAt || PlayerInfo.Self is not { } self)
        {
            return;
        }

        if (Vector3.Distance(self.Position, chest.Position) > ChestReach + chest.HitboxRadius)
        {
            if (!navigator.Busy)
            {
                navigator.MoveTo(chest.Position);
            }

            return;
        }

        navigator.Stop();
        nextChestAt = now + ChestRetryMs;
        LootRoller.Open(chest);
    }

    private void FinishLoot(long now, bool paidOut)
    {
        if (!lootSeen)
        {
            RunLog.Warning("No loot showed up after the clear.");
        }
        else if (weeklyBaseline.Count == 0)
        {
            MarkTokenDone("no weekly-limited loot was offered");
        }
        else if (!weeklyRollable)
        {
            MarkTokenDone("this week's reward was already claimed");
        }
        else if (TokenArrived(weeklyBaseline))
        {
            MarkTokenDone("token received");
        }
        else
        {
            // The chest pays out when the last player has rolled or its timer runs out, which can be after we left.
            tokenWatch = new TokenWatch(Duty!.Id, new Dictionary<uint, int>(weeklyBaseline), now + (paidOut ? TokenWatchPaidMs : TokenWatchOpenMs));
        }

        BeginLeaving(now);
    }

    private void BeginLeaving(long now)
    {
        navigator.Stop();
        leaveAt = now + (random.Next(Math.Max(0, config.LeaveMinSeconds), Math.Max(config.LeaveMinSeconds, config.LeaveMaxSeconds) + 1) * 1000L);
        nextLeaveAt = 0;
        Phase = RunPhase.Leaving;
    }

    private void Leave(long now)
    {
        Status = Loc.T(L.Status.Leaving);
        if (!GoodbyeSaid(now) || now < leaveAt || Prompts.ConfirmYesNo() || now < nextLeaveAt)
        {
            return;
        }

        nextLeaveAt = now + LeaveRetryMs;
        DutyFinder.Leave();
    }

    private void WatchToken(long now)
    {
        if (tokenWatch is not { } watch || !PlayerInfo.Ready)
        {
            return;
        }

        if (TokenArrived(watch.Baseline))
        {
            tokenWatch = null;
            MarkTokenDone(watch.DutyId, "token received");
        }
        else if (now >= watch.ExpiresAt)
        {
            tokenWatch = null;
            RunLog.Info("No token from that chest: the roll was lost.");
        }
    }

    private static bool TokenArrived(Dictionary<uint, int> baseline)
    {
        foreach (var (item, held) in baseline)
        {
            if (PlayerInfo.ItemCount(item) > held)
            {
                return true;
            }
        }

        return false;
    }

    private void MarkTokenDone(string why) => MarkTokenDone(Duty!.Id, why);

    private void MarkTokenDone(uint dutyId, string why)
    {
        if (RaidTiers.Newest(DutyCatalog.Tiers)?.Duties.Any(duty => duty.Id == dutyId) != true)
        {
            return;
        }

        if (WeeklyLedger.MarkDone(config.Weeks, PlayerInfo.CharacterId, dutyId, DateTime.UtcNow))
        {
            config.Save();
            RunLog.Info($"{DutyCatalog.ById(dutyId)?.Name}: done for this week ({why}).");
        }
    }

    // For the status line; Names is its counterpart for the log.
    private static string Describe(QueueTarget target)
    {
        if (target.IsRoulette)
        {
            return Loc.T(L.Status.Roulette);
        }

        var first = DutyCatalog.ById(target.Duties[0])?.Name ?? $"duty {target.Duties[0]}";
        return target.Duties.Count == 1 ? first : Loc.T(L.Status.AndMore, first, target.Duties.Count - 1);
    }

    private static string Names(DutySet duties)
    {
        if (duties.Count == 0)
        {
            return RouletteName;
        }

        var names = new string[duties.Count];
        for (var index = 0; index < names.Length; index++)
        {
            names[index] = DutyCatalog.ById(duties[index])?.Name ?? $"duty {duties[index]}";
        }

        return string.Join(", ", names);
    }
}

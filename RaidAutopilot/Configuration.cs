using Dalamud.Configuration;
using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Run;
using System.Runtime.InteropServices;

namespace RaidAutopilot;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; }

    public bool DailyRoulette { get; set; } = true;
    public bool WeeklyTokens { get; set; } = true;
    public bool Tomestones { get; set; }
    public TomestoneSource TomestoneSource { get; set; } = TomestoneSource.Roulette;
    public uint TomestoneDutyId { get; set; }
    public bool SpecificDuty { get; set; }

    // Registered for together, like ticking several duties in the Duty Finder; the game allows five.
    public List<uint> SpecificDutyIds { get; set; } = [];
    public int SpecificRuns { get; set; } = 1;

    // A lost roll means the fight is run again; this stops a week of bad luck from looping all night.
    public int MaxRunsPerTokenDuty { get; set; } = 4;

    public TankMode TankMode { get; set; } = TankMode.Auto;
    public int TankPullAfterSeconds { get; set; } = 30;
    public RaiseMode RaiseMode { get; set; } = RaiseMode.SwiftcastOnly;
    public RotationSource Rotation { get; set; } = RotationSource.BossMod;

    public bool GreetOnEntry { get; set; }
    public string GreetingText { get; set; } = "Hello!";
    public bool SayGoodbye { get; set; }
    public string GoodbyeText { get; set; } = "Thanks for the run!";

    // Leaves as soon as the fight ends; whatever the chest held is forfeited.
    public bool SkipLoot { get; set; }
    public LootChoice WeeklyLoot { get; set; } = LootChoice.NeedIfPossible;
    public LootChoice OtherLoot { get; set; } = LootChoice.Greed;
    public int LootSettleSeconds { get; set; } = 90;

    public int RequeueMinSeconds { get; set; } = 8;
    public int RequeueMaxSeconds { get; set; } = 25;
    public int LeaveMinSeconds { get; set; } = 3;
    public int LeaveMaxSeconds { get; set; } = 9;
    public bool WithdrawOnStop { get; set; } = true;
    public bool DragWindowFromAnywhere { get; set; }

    public Dictionary<ulong, WeekRecord> Weeks { get; set; } = [];

    public PlanSettings Plan() => new(DailyRoulette, WeeklyTokens, Tomestones, TomestoneSource, TomestoneDutyId,
        SpecificDuty, ChosenDuties(), SpecificRuns, MaxRunsPerTokenDuty);

    public DutySet ChosenDuties() => DutySet.Of(CollectionsMarshal.AsSpan(SpecificDutyIds));

    public void Save()
    {
        saveAt = null;
        Plugin.PluginInterface.SavePluginConfig(this);
    }

    // A dragged slider changes every frame; this writes the file once the dragging has settled.
    public void SaveSoon() => saveAt = Environment.TickCount64 + SaveDelayMs;

    public void Flush()
    {
        if (saveAt is { } at && Environment.TickCount64 >= at)
        {
            Save();
        }
    }

    private const int SaveDelayMs = 400;

    private long? saveAt;
}

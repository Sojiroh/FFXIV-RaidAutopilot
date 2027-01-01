using AutopilotUI.Shell;
using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Duties;
using RaidAutopilot.Core.Run;
using System.Numerics;

namespace RaidAutopilot.Windows.Sections;

// What the header pill, the dock and the Run page all say about the run, resolved in one place.
internal static class RunStatus
{
    public static AppStatus Resolve(Plugin plugin)
    {
        var controller = plugin.Controller;
        if (controller.Running)
        {
            var (accent, accentSoft, phase) = Palette(controller.Phase);
            return AppStatus.Running(accent, accentSoft, phase, controller.Status);
        }

        var blocker = controller.StartBlocker();
        if (!plugin.Backend.Available || !plugin.Navigator.Available)
        {
            return AppStatus.SetupNeeded(blocker?.Shown ?? string.Empty);
        }

        return blocker is { } reason ? AppStatus.NotReady(reason.Shown) : AppStatus.Ready(GoalSummary(Plugin.Cfg));
    }

    public static (Vector4 Accent, Vector4 AccentSoft, string Label) Palette(RunPhase phase) => phase switch
    {
        RunPhase.Queued => (Styling.AccentArc, Styling.AccentArcSoft, Loc.T(L.Phase.InQueue)),
        RunPhase.Prepull => (Styling.AccentAmber, Styling.AccentAmberSoft, Loc.T(L.Phase.WaitingPull)),
        RunPhase.Fighting => (Styling.AccentRose, Styling.AccentRoseSoft, Loc.T(L.Phase.Fighting)),
        RunPhase.Looting => (Styling.AccentMint, Styling.AccentMintSoft, Loc.T(L.Phase.Loot)),
        RunPhase.Leaving => (Styling.AccentMint, Styling.AccentMintSoft, Loc.T(L.Phase.Leaving)),
        _ => (Styling.AccentBlue, Styling.AccentBlueSoft, Loc.T(L.Phase.Preparing)),
    };

    private static (bool, bool, bool, bool, DutySet, int, int) summarized;
    private static string? summary;

    // Drawn every frame in two places, so the text is only rebuilt when a goal or the language changes.
    public static string GoalSummary(Configuration config)
    {
        var goals = (config.DailyRoulette, config.WeeklyTokens, config.Tomestones, config.SpecificDuty, config.ChosenDuties(), config.SpecificRuns, Loc.Version);
        if (summary == null || goals != summarized)
        {
            summarized = goals;
            summary = BuildSummary(config);
        }

        return summary;
    }

    private static string BuildSummary(Configuration config)
    {
        var parts = new List<string>(4);
        if (config.DailyRoulette) parts.Add(Loc.T(L.Goal.Roulette));
        if (config.WeeklyTokens) parts.Add(Loc.T(L.Goal.WeeklyClear));
        if (config.Tomestones) parts.Add(Loc.T(L.Goal.Tomestones));
        var chosen = config.ChosenDuties();
        if (config.SpecificDuty && chosen.Count > 0)
        {
            var duties = chosen.Count == 1 && DutyCatalog.ById(chosen[0]) is { } only ? only.Name : Loc.Plural(L.Goal.Duties, chosen.Count);
            parts.Add(config.SpecificRuns > 0 ? $"{duties} ×{config.SpecificRuns}" : duties);
        }

        return parts.Count == 0 ? Loc.T(L.Goal.None) : string.Join(" · ", parts);
    }

    public static string GoalName(GoalKind goal) => Loc.T(goal switch
    {
        GoalKind.DailyRoulette => L.Goal.DailyRoulette,
        GoalKind.WeeklyTokens => L.Goal.WeeklyClear,
        GoalKind.Tomestones => L.Goal.Tomestones,
        _ => L.Goal.ChosenDuty,
    });

    public static string RoleName(RaidRole role) => Loc.T(role switch
    {
        RaidRole.Tank => L.Role.Tank,
        RaidRole.Healer => L.Role.Healer,
        RaidRole.Dps => L.Role.Dps,
        _ => L.Role.None,
    });
}

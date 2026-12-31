using RaidAutopilot.Core.Duties;
using RaidAutopilot.Core.Run;
using System.Numerics;

namespace RaidAutopilot.Windows.Sections;

// What the header pill, the dock and the Run page all say about the run, resolved in one place.
internal static class RunStatus
{
    public enum Kind { SetupNeeded, NotReady, Ready, Running }

    public readonly record struct Info(Kind Kind, Vector4 Accent, Vector4 AccentSoft, string Label, string Title, string Detail);

    public static Info Resolve(Plugin plugin)
    {
        var controller = plugin.Controller;
        if (controller.Running)
        {
            var (accent, accentSoft, phase) = Palette(controller.Phase);
            return new Info(Kind.Running, accent, accentSoft, "Running", phase, controller.Status);
        }

        var blocker = controller.StartBlocker();
        if (!plugin.Backend.Available || !plugin.Navigator.Available)
        {
            return new Info(Kind.SetupNeeded, Styling.AccentRose, Styling.AccentRoseSoft, "Setup", "Setup needed", blocker ?? string.Empty);
        }

        return blocker != null
            ? new Info(Kind.NotReady, Styling.AccentAmber, Styling.AccentAmberSoft, "Not ready", "Not ready", blocker)
            : new Info(Kind.Ready, Styling.AccentMint, Styling.AccentMintSoft, "Ready", "Ready when you are", GoalSummary(Plugin.Cfg));
    }

    public static (Vector4 Accent, Vector4 AccentSoft, string Label) Palette(RunPhase phase) => phase switch
    {
        RunPhase.Queued => (Styling.AccentArc, Styling.AccentArcSoft, "In queue"),
        RunPhase.Prepull => (Styling.AccentAmber, Styling.AccentAmberSoft, "Waiting for the pull"),
        RunPhase.Fighting => (Styling.AccentRose, Styling.AccentRoseSoft, "Fighting"),
        RunPhase.Looting => (Styling.AccentMint, Styling.AccentMintSoft, "Loot"),
        RunPhase.Leaving => (Styling.AccentMint, Styling.AccentMintSoft, "Leaving"),
        _ => (Styling.AccentBlue, Styling.AccentBlueSoft, "Preparing"),
    };

    private static (bool, bool, bool, bool, DutySet, int) summarized;
    private static string? summary;

    // Drawn every frame in two places, so the text is only rebuilt when a goal changes.
    public static string GoalSummary(Configuration config)
    {
        var goals = (config.DailyRoulette, config.WeeklyTokens, config.Tomestones, config.SpecificDuty, config.ChosenDuties(), config.SpecificRuns);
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
        if (config.DailyRoulette) parts.Add("Roulette");
        if (config.WeeklyTokens) parts.Add("Weekly clear");
        if (config.Tomestones) parts.Add("Tomestones");
        var chosen = config.ChosenDuties();
        if (config.SpecificDuty && chosen.Count > 0)
        {
            var duties = chosen.Count == 1 ? DutyCatalog.ById(chosen[0])?.Name ?? "1 duty" : $"{chosen.Count} duties";
            parts.Add(config.SpecificRuns > 0 ? $"{duties} ×{config.SpecificRuns}" : duties);
        }

        return parts.Count == 0 ? "No goal picked" : string.Join(" · ", parts);
    }

    public static string GoalName(GoalKind goal) => goal switch
    {
        GoalKind.DailyRoulette => "Daily roulette",
        GoalKind.WeeklyTokens => "Weekly clear",
        GoalKind.Tomestones => "Tomestones",
        _ => "Chosen duty",
    };
}

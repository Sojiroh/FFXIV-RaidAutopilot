using AutopilotUI.Shell;
using RaidAutopilot.Windows.Sections;

namespace RaidAutopilot.Windows;

// Tells the window's header, dock and mini player about the run, and passes their buttons on to it.
internal sealed class RunDriver(Plugin plugin) : IRunDriver
{
    public bool Running => plugin.Controller.Running;

    public AppStatus Status => RunStatus.Resolve(plugin);

    public string Plan => RunStatus.GoalSummary(Plugin.Cfg);

    public string Progress => Loc.T(L.Dock.Progress, plugin.Controller.RunsCompleted, Formatting.Elapsed(plugin.Controller.Elapsed));

    public FinishAction? Finish => plugin.Controller.StopAfterDuty
        ? new FinishAction(Loc.T(L.Dock.StoppingAfter), Loc.T(L.Dock.KeepGoing), Styling.AccentMint)
        : new FinishAction(Loc.T(L.Dock.FinishThenStop), Loc.T(L.Dock.FinishDetail), Styling.AccentAmber);

    public void Start() => plugin.Controller.Start();

    public void Stop() => plugin.Controller.Stop(L.Stop.ByYou);

    public void ToggleFinish() => plugin.Controller.StopAfterDuty = !plugin.Controller.StopAfterDuty;
}

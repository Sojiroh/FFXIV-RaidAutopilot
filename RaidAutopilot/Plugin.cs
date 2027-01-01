using AutopilotUI.Pages;
using AutopilotUI.Shell;
using Dalamud.Game.Command;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Duties;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Ipc;
using RaidAutopilot.Core.Run;
using RaidAutopilot.Windows;
using RaidAutopilot.Windows.Pages;

namespace RaidAutopilot;

public sealed class Plugin : IDalamudPlugin
{
    public const string DisplayName = "Raid Autopilot";
    public const string InternalName = "RaidAutopilot";

    private const string PrimaryCommand = "/ra";
    private const string AliasCommand = "/raidautopilot";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;

    internal static Configuration Cfg { get; private set; } = null!;

    internal ICombatBackend Backend { get; }
    internal WrathRotation Wrath { get; }
    internal Navigator Navigator { get; }
    internal RunController Controller { get; }

    private readonly WindowSystem windows = new(InternalName);
    private readonly AppWindow appWindow;
    private readonly AppPage runPage;
    private readonly AppPage settingsPage;
    private readonly AppPage logPage;
    private readonly AppPage aboutPage;
    private readonly CommandInfo commandInfo;

    public Plugin()
    {
        ECommonsMain.Init(PluginInterface, this);

        Cfg = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        AutopilotApp.Initialize(PluginInterface, Cfg, "RA", static () => DutyCatalog.Duties.Select(static duty => duty.Name));
        Backend = new BossModBackend();
        Wrath = new WrathRotation();
        Navigator = new Navigator();
        Controller = new RunController(Cfg, Backend, Wrath, Navigator);

        var run = new RunPage();
        var settings = new SettingsPage();
        runPage = new AppPage(L.Nav.Run, FontAwesomeIcon.Play, () => run.Draw(this));
        settingsPage = new AppPage(L.Nav.Settings, FontAwesomeIcon.SlidersH, () => settings.Draw(this))
        {
            Badge = () => Backend.Available && Navigator.Available ? null : Styling.AccentRose,
        };
        logPage = LogPage.Create(static () => PlayerInfo.Self?.ClassJob.Value.Abbreviation.ExtractText());
        aboutPage = AboutPage.Create(new AboutInfo
        {
            Commands =
            [
                (PrimaryCommand, L.Command.Open),
                ($"{PrimaryCommand} start", L.Command.Start),
                ($"{PrimaryCommand} stop", L.Command.Stop),
                ($"{PrimaryCommand} status", L.Command.Status),
                ($"{PrimaryCommand} settings, {PrimaryCommand} log, {PrimaryCommand} about", L.Command.Pages),
                ($"{PrimaryCommand} reset", L.Command.Reset),
            ],
            Notes = [L.About.RealPeople],
        });
        appWindow = new AppWindow([runPage, settingsPage, logPage, aboutPage], new RunDriver(this));
        windows.AddWindow(appWindow);

        commandInfo = new CommandInfo(OnCommand) { HelpMessage = Loc.T(L.Plugin.CommandHelp) };
        CommandManager.AddHandler(PrimaryCommand, commandInfo);
        CommandManager.AddHandler(AliasCommand, commandInfo);
        Loc.Changed += OnLanguageChanged;

        PluginInterface.UiBuilder.Draw += windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleRun;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettings;
    }

    public void Dispose()
    {
        Loc.Changed -= OnLanguageChanged;
        PluginInterface.UiBuilder.Draw -= windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleRun;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettings;
        windows.RemoveAllWindows();
        AutopilotApp.Dispose();

        CommandManager.RemoveHandler(PrimaryCommand);
        CommandManager.RemoveHandler(AliasCommand);

        Controller.Dispose();
        ECommonsMain.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "start":
                Controller.Start();
                Say(Controller.Running ? Loc.T(L.Plugin.RunStarted) : Loc.T(L.Plugin.CannotStart, Controller.Status));
                break;
            case "stop":
                Say(Loc.T(Controller.Running ? L.Plugin.RunStopped : L.Plugin.NoRun));
                Controller.Stop(L.Stop.ByYou);
                break;
            case "status":
                Say(Controller.Running ? Loc.Plural(L.Plugin.Status, Controller.RunsCompleted, Controller.Status)
                    : Controller.StartBlocker() is { } blocker ? Loc.T(L.Plugin.Idle, blocker.Shown)
                    : Loc.T(L.Plugin.IdleReady));
                break;
            case "settings" or "config":
                ToggleSettings();
                break;
            case "log":
                appWindow.TogglePage(logPage);
                break;
            case "about":
                appWindow.TogglePage(aboutPage);
                break;
            case "reset":
                appWindow.ResetPlacement();
                break;
            default:
                ToggleRun();
                break;
        }
    }

    private void OnLanguageChanged() => commandInfo.HelpMessage = Loc.T(L.Plugin.CommandHelp);

    private void ToggleRun() => appWindow.TogglePage(runPage);

    private void ToggleSettings() => appWindow.TogglePage(settingsPage);

    private static void Say(string text) => Svc.Chat.Print($"{RunLog.Prefix} {text}");
}

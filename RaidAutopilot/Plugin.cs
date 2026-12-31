using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using RaidAutopilot.Core;
using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Ipc;
using RaidAutopilot.Core.Run;
using RaidAutopilot.Windows;
using RaidAutopilot.Windows.Shell;

namespace RaidAutopilot;

public sealed class Plugin : IDalamudPlugin
{
    public const string DisplayName = "Raid Autopilot";
    public const string InternalName = "RaidAutopilot";
    public const string RepoUrl = "https://github.com/Sojiroh/FFXIV-RaidAutopilot";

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

    public Plugin()
    {
        ECommonsMain.Init(PluginInterface, this);

        Cfg = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Backend = new BossModBackend();
        Wrath = new WrathRotation();
        Navigator = new Navigator();
        Controller = new RunController(Cfg, Backend, Wrath, Navigator);

        Fonts.Initialize(PluginInterface.UiBuilder, PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty);
        appWindow = new AppWindow(this);
        windows.AddWindow(appWindow);

        var command = new CommandInfo(OnCommand) { HelpMessage = $"Open {DisplayName}. Also: {PrimaryCommand} start, stop, status, settings, log, about, reset." };
        CommandManager.AddHandler(PrimaryCommand, command);
        CommandManager.AddHandler(AliasCommand, command);

        PluginInterface.UiBuilder.Draw += windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleRun;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettings;
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleRun;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettings;
        windows.RemoveAllWindows();
        Fonts.Dispose();
        Cfg.Save();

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
                Say(Controller.Running ? "Run started." : $"Cannot start: {Controller.Status}.");
                break;
            case "stop":
                Say(Controller.Running ? "Run stopped." : "No run in progress.");
                Controller.Stop("Stopped by you");
                break;
            case "status":
                Say(Controller.Running ? $"{Controller.Status} ({Controller.RunsCompleted} duties cleared)." : $"Idle: {Controller.StartBlocker() ?? "ready"}.");
                break;
            case "settings" or "config":
                ToggleSettings();
                break;
            case "log":
                appWindow.TogglePage(AppWindow.Page.Log);
                break;
            case "about":
                appWindow.TogglePage(AppWindow.Page.About);
                break;
            case "reset":
                appWindow.ResetPlacement();
                break;
            default:
                ToggleRun();
                break;
        }
    }

    private void ToggleRun() => appWindow.TogglePage(AppWindow.Page.Run);

    private void ToggleSettings() => appWindow.TogglePage(AppWindow.Page.Settings);

    private static void Say(string text) => Svc.Chat.Print($"{RunLog.Prefix} {text}");
}

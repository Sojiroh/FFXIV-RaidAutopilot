using RaidAutopilot.Core.Run;
using RaidAutopilot.Windows.Components;
using RaidAutopilot.Windows.Sections;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using System.Numerics;

namespace RaidAutopilot.Windows.Shell;

internal static class ActionDock
{
    private const float PadX = 18f;
    private const float ButtonGap = 12f;

    public static void Draw(Plugin plugin, Vector2 size, float windowRounding)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var origin = ImGui.GetCursorScreenPos();
        var end = origin + size;
        var dl = ImGui.GetWindowDrawList();
        Dock.Background(dl, origin, end, windowRounding);

        var padX = PadX * scale;
        var buttonHeight = Layout.HeroButtonHeight * scale;
        var innerWidth = size.X - padX * 2f;
        ImGui.SetCursorScreenPos(new Vector2(origin.X + padX, origin.Y + (size.Y - buttonHeight) * 0.5f));

        var controller = plugin.Controller;
        if (controller.Running) DrawRunning(controller, innerWidth);
        else DrawStart(plugin, innerWidth);

        ImGui.SetCursorScreenPos(origin);
        ImGui.Dummy(size);
    }

    private static void DrawRunning(RunController controller, float innerWidth)
    {
        var gap = ButtonGap * ImGuiHelpers.GlobalScale;
        var half = (innerWidth - gap) * 0.5f;
        var origin = ImGui.GetCursorScreenPos();
        if (StopButton.Draw($"{controller.RunsCompleted} cleared · {Formatting.Elapsed(controller.Elapsed)}", half))
        {
            controller.Stop("Stopped by you");
        }

        ImGui.SetCursorScreenPos(new Vector2(origin.X + half + gap, origin.Y));
        var (title, detail, accent) = FinishButton(controller);
        if (HeroButton.Draw(FontAwesomeIcon.FlagCheckered, title, detail, accent, true, null, half))
        {
            controller.StopAfterDuty = !controller.StopAfterDuty;
        }
    }

    public static (string Title, string Detail, Vector4 Accent) FinishButton(RunController controller) => controller.StopAfterDuty
        ? ("Stopping after this duty", "Click to keep going", Styling.AccentMint)
        : ("Finish, then stop", "Stops once the current duty is done", Styling.AccentAmber);

    private static void DrawStart(Plugin plugin, float innerWidth)
    {
        var info = RunStatus.Resolve(plugin);
        var enabled = info.Kind == RunStatus.Kind.Ready;
        if (StartButton.Draw(RunStatus.GoalSummary(Plugin.Cfg), enabled, enabled ? null : info.Detail, innerWidth))
        {
            plugin.Controller.Start();
        }
    }
}

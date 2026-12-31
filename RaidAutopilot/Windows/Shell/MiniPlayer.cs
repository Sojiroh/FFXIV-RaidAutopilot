using RaidAutopilot.Windows.Components;
using RaidAutopilot.Windows.Sections;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using System.Numerics;

namespace RaidAutopilot.Windows.Shell;

// The slim bar that keeps a run in view, and stoppable, from the pages that are not the Run page.
internal static class MiniPlayer
{
    private const float PadX = 18f;
    private const float ButtonSize = 34f;
    private const float ButtonGap = 6f;
    private const float BarWidth = 160f;
    private const float BarHeight = 8f;

    public static bool Draw(Plugin plugin, Vector2 size, float windowRounding)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var origin = ImGui.GetCursorScreenPos();
        var end = origin + size;
        var dl = ImGui.GetWindowDrawList();
        var controller = plugin.Controller;
        var (accent, accentSoft, label) = RunStatus.Palette(controller.Phase);

        Dock.Background(dl, origin, end, windowRounding);

        var padX = PadX * scale;
        var buttonSize = ButtonSize * scale;
        var controlsWidth = buttonSize * 2f + ButtonGap * scale;
        ImGui.SetCursorScreenPos(origin);
        var hit = Hit.Area("##ra_mini_open", new Vector2(size.X - padX - controlsWidth - 8f * scale, size.Y));
        var hover = Motion.Hover(Motion.Key("##ra_mini_open"), hit.Hovered);
        if (hover > 0.01f)
        {
            Paint.Fill(dl, origin, end, Styling.WithAlpha(Styling.Surface2, 0.35f * hover), windowRounding, ImDrawFlags.RoundCornersBottom);
        }

        var midY = origin.Y + size.Y * 0.5f;
        Paint.Dot(dl, new Vector2(origin.X + padX + 4f * scale, midY), 4f * scale,
            Styling.PulseColor(accent, accentSoft, Styling.PulseMedium));

        var barWidth = BarWidth * scale;
        var barRight = end.X - padX - controlsWidth - 16f * scale;
        var barX = barRight - barWidth;
        Paint.IndeterminateBar(dl, new Vector2(barX, midY - BarHeight * scale * 0.5f), barWidth, BarHeight * scale, accent);

        var textX = origin.X + padX + 22f * scale;
        var phaseSize = TextDraw.SmallCapsSize(label);
        var lineHeight = ImGui.GetTextLineHeight();
        var gap = 2f * scale;
        var top = midY - (phaseSize.Y + gap + lineHeight) * 0.5f;
        TextDraw.SmallCaps(label, new Vector2(textX, top), accentSoft);
        TextDraw.At(TextDraw.Truncate(controller.Status, barX - 16f * scale - textX), new Vector2(textX, top + phaseSize.Y + gap), Styling.TextStrong);

        ImGui.SetCursorScreenPos(new Vector2(end.X - padX - buttonSize, midY - buttonSize * 0.5f));
        if (IconButton.Draw(FontAwesomeIcon.Stop, "##ra_mini_stop", buttonSize, Styling.AccentRose, "Stop the run"))
        {
            controller.Stop("Stopped by you");
        }

        var (title, detail, finishAccent) = ActionDock.FinishButton(controller);
        ImGui.SetCursorScreenPos(new Vector2(end.X - padX - controlsWidth, midY - buttonSize * 0.5f));
        if (IconButton.Draw(FontAwesomeIcon.FlagCheckered, "##ra_mini_finish", buttonSize, finishAccent, $"{title}: {detail}"))
        {
            controller.StopAfterDuty = !controller.StopAfterDuty;
        }

        ImGui.SetCursorScreenPos(origin);
        ImGui.Dummy(size);
        return hit.Clicked;
    }
}

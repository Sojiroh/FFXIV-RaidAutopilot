using RaidAutopilot.Core;
using RaidAutopilot.Core.Game;
using Dalamud.Plugin;
using ECommons.DalamudServices;
using RaidAutopilot.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Numerics;
using System.Text;

namespace RaidAutopilot.Windows.Pages;

internal sealed class LogPage
{
    private const string TimeFormat = "HH:mm:ss";
    private const float TimeColumn = 74f;

    private LogLine[] lines = [];
    private int version = -1;

    public void Draw()
    {
        PageHeader.Draw("Log", "What the run did, newest at the bottom. Copy it when something goes wrong.");
        RunLog.MarkSeen();
        if (version != RunLog.Version)
        {
            version = RunLog.Version;
            lines = RunLog.Snapshot();
        }

        if (PillButton.Draw("##ra_log_copy", "Copy log", Styling.AccentArc, PillButton.Emphasis.Tinted, FontAwesomeIcon.Copy, lines.Length > 0))
        {
            ImGui.SetClipboardText(Text());
        }

        ImGui.SameLine();
        if (PillButton.Draw("##ra_log_clear", "Clear", Styling.AccentRose, PillButton.Emphasis.Ghost, FontAwesomeIcon.Trash, lines.Length > 0))
        {
            RunLog.Clear();
        }

        Styling.VSpace(8f);
        using var list = ImRaii.Child("##ra_log_lines", new Vector2(-1f, -1f), false, ImGuiWindowFlags.None);
        if (!list)
        {
            return;
        }

        if (lines.Length == 0)
        {
            TextDraw.Hint("Nothing logged yet.");
            return;
        }

        var timeColumn = TimeColumn * ImGuiHelpers.GlobalScale;
        using (Fonts.PushCaption())
        {
            foreach (var line in lines)
            {
                var left = ImGui.GetCursorPosX();
                using (ImRaii.PushColor(ImGuiCol.Text, Styling.TextMuted))
                {
                    ImGui.TextUnformatted(line.At.ToString(TimeFormat));
                }

                ImGui.SameLine(left + timeColumn);
                using (ImRaii.PushColor(ImGuiCol.Text, Color(line.Level)))
                {
                    ImGui.TextWrapped(line.Text);
                }
            }
        }

        if (ImGui.GetScrollY() >= ImGui.GetScrollMaxY())
        {
            ImGui.SetScrollHereY(1f);
        }
    }

    private static Vector4 Color(LogLevel level) => level switch
    {
        LogLevel.Error => Styling.AccentRoseSoft,
        LogLevel.Warning => Styling.AccentAmberSoft,
        LogLevel.Debug => Styling.TextDim,
        _ => Styling.TextSecondary,
    };

    // Starts with what a bug report needs to be placed: versions, zone and job.
    private string Text()
    {
        var text = new StringBuilder();
        text.Append(Plugin.DisplayName).Append(' ').Append(typeof(Plugin).Assembly.GetName().Version)
            .Append(" · Dalamud ").Append(typeof(IDalamudPluginInterface).Assembly.GetName().Version)
            .Append(" · zone ").Append(Svc.ClientState.TerritoryType)
            .Append(" · ").Append(PlayerInfo.Self?.ClassJob.Value.Abbreviation.ExtractText() ?? "no character")
            .AppendLine();
        foreach (var line in lines)
        {
            text.Append(line.At.ToString(TimeFormat)).Append(' ').Append(line.Level).Append(' ').AppendLine(line.Text);
        }

        return text.ToString();
    }
}

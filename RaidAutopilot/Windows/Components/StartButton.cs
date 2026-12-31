using Dalamud.Interface;

namespace RaidAutopilot.Windows.Components;

internal static class StartButton
{
    public static bool Draw(string sublabel, bool enabled, string? disabledReason = null, float width = 0f)
        => HeroButton.Draw(FontAwesomeIcon.Play, "Start", sublabel, Styling.AccentArc, enabled, disabledReason, width);
}

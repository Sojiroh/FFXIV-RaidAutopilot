using RaidAutopilot.Windows.Components;
using RaidAutopilot.Windows.Sections;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace RaidAutopilot.Windows.Pages;

internal sealed class AboutPage
{
    private const string Author = "Sojiroh";
    private const string Licence = "AGPL-3.0-or-later";

    // Attribution required by the NOTICE of the original project; never translated or altered.
    private const string CreditText = "Based on Auto PVP Series Grind by XeldarAlz";
    private const string CreditUrl = "https://github.com/XeldarAlz/FFXIV-AutoPVPSeriesGrind";

    private static readonly string version = typeof(Plugin).Assembly.GetName().Version?.ToString() ?? "unknown";

    public void Draw()
    {
        PageHeader.Draw(Plugin.DisplayName, "Normal raids, queued and cleared for you.");

        using (SettingsGroup.Begin("About"))
        {
            Fact("Version", version);
            Fact("Made by", Author);
            Fact("Licence", Licence);
            SettingsRow.Draw("Source", Plugin.RepoUrl, PillButton.Width("Open", FontAwesomeIcon.ExternalLinkAlt) / ImGuiHelpers.GlobalScale,
                static () =>
                {
                    if (PillButton.Draw("##ra_about_source", "Open", Styling.AccentArc, PillButton.Emphasis.Tinted, FontAwesomeIcon.ExternalLinkAlt))
                    {
                        UrlActions.OpenOrCopy(Plugin.RepoUrl);
                    }
                });
        }

        using (SettingsGroup.Begin("Commands"))
        {
            Fact("/ra", "Opens this window");
            Fact("/ra start", "Starts a run with the goals ticked on the Run page");
            Fact("/ra stop", "Stops the run");
            Fact("/ra status", "Prints what the run is doing");
            Fact("/ra settings, /ra log, /ra about", "Open that page");
            Fact("/ra reset", "Puts the window back on screen at its default size");
        }

        using (SettingsGroup.Begin("Credits"))
        {
            SettingsRow.Note("The window, its components and its look come from another plugin of this series:", Styling.TextSecondary);
            SettingsRow.Note(CreditText, Styling.TextStrong);
            if (PillButton.Draw("##ra_about_credit", CreditUrl, Styling.AccentArc, PillButton.Emphasis.Ghost, FontAwesomeIcon.ExternalLinkAlt))
            {
                UrlActions.OpenOrCopy(CreditUrl);
            }

            SettingsRow.Note("The other seven players in a duty are real people. Watch the first runs on each job, and stop the run if the character is not pulling its weight.");
        }
    }

    private static void Fact(string label, string value) => SettingsControls.DrawValue(label, null, value, Styling.TextStrong);
}

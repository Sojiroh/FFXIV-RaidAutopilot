using RaidAutopilot.Core.Duties;
using RaidAutopilot.Windows.Components;

namespace RaidAutopilot.Windows.Sections;

// Every normal raid in one searchable list, newest tier first.
internal static class DutyPicker
{
    private static string[]? pickLabels;
    private static string[]? addLabels;
    private static uint[] ids = [];

    // Shows the chosen duty and replaces it.
    public static void Draw(string id, Func<uint> getter, Action<uint> setter)
    {
        pickLabels ??= Build("Pick a duty");
        var selected = Math.Max(0, Array.IndexOf(ids, getter()));
        if (Dropdown.Draw(id, pickLabels, ref selected, SettingsControls.DutyComboWidth, searchable: true))
        {
            setter(ids[selected]);
            Plugin.Cfg.SaveSoon();
        }
    }

    // Always rests on its prompt; the duty picked from it is returned once. 0 when nothing was picked.
    public static uint DrawAdd(string id)
    {
        addLabels ??= Build("Add a duty");
        var selected = 0;
        return Dropdown.Draw(id, addLabels, ref selected, SettingsControls.DutyComboWidth, searchable: true) ? ids[selected] : 0;
    }

    private static string[] Build(string prompt)
    {
        var duties = DutyCatalog.Tiers.Reverse().SelectMany(tier => tier.Duties).ToList();
        ids = [0, .. duties.Select(duty => duty.Id)];
        return [prompt, .. duties.Select(duty => duty.Name)];
    }
}

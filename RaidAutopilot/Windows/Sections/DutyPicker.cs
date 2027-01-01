using RaidAutopilot.Core.Duties;
using AutopilotUI.Components;

namespace RaidAutopilot.Windows.Sections;

// Every normal raid in one searchable list, newest tier first.
internal static class DutyPicker
{
    private static string[]? pickLabels;
    private static string[]? addLabels;
    private static uint[] ids = [];
    private static int version;

    public const float ComboWidth = 300f;

    // Shows the chosen duty and replaces it.
    public static void Draw(string id, Func<uint> getter, Action<uint> setter)
    {
        Refresh();
        var selected = Math.Max(0, Array.IndexOf(ids, getter()));
        if (Dropdown.Draw(id, pickLabels!, ref selected, ComboWidth, searchable: true))
        {
            setter(ids[selected]);
            Plugin.Cfg.SaveSoon();
        }
    }

    // Always rests on its prompt; the duty picked from it is returned once. 0 when nothing was picked.
    public static uint DrawAdd(string id)
    {
        Refresh();
        var selected = 0;
        return Dropdown.Draw(id, addLabels!, ref selected, ComboWidth, searchable: true) ? ids[selected] : 0;
    }

    // The duty names never change; the prompt on top of them follows the language.
    private static void Refresh()
    {
        if (pickLabels is not null && version == Loc.Version)
        {
            return;
        }

        version = Loc.Version;
        var duties = DutyCatalog.Tiers.Reverse().SelectMany(tier => tier.Duties).ToList();
        ids = [0, .. duties.Select(duty => duty.Id)];
        pickLabels = [Loc.T(L.Run.PickDuty), .. duties.Select(duty => duty.Name)];
        addLabels = [Loc.T(L.Run.AddDuty), .. duties.Select(duty => duty.Name)];
    }
}

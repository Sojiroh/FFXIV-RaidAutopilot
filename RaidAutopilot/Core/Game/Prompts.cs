using ECommons.DalamudServices;
using ECommons.UIHelpers.AddonMasterImplementations;
using Lumina.Excel.Sheets;

namespace RaidAutopilot.Core.Game;

// The yes/no dialogs a party member can put on screen during a duty.
internal static unsafe class Prompts
{
    private const string YesNoAddon = "SelectYesno";

    // Addon row "A ready check has been commenced. Inform your comrades that you are ready?"
    private const uint ReadyCheckText = 8133;

    // Status "Raise": someone's resurrection is waiting to be accepted.
    private const uint RaiseStatus = 148;

    private static string? readyCheckLine;

    public static bool AnswerReadyCheck()
    {
        if (!TryGetYesNo(out var prompt))
        {
            return false;
        }

        readyCheckLine ??= FirstLine(Svc.Data.GetExcelSheet<Addon>().GetRow(ReadyCheckText).Text.ExtractText());
        if (readyCheckLine.Length == 0 || !Flatten(prompt.Text).Contains(readyCheckLine, StringComparison.Ordinal))
        {
            return false;
        }

        prompt.Yes();
        return true;
    }

    // While dead with a raise pending, the only yes/no on screen is the offer to accept it.
    public static bool AcceptRaise()
    {
        if (!PlayerInfo.HasStatus(RaiseStatus) || !TryGetYesNo(out var prompt))
        {
            return false;
        }

        prompt.Yes();
        return true;
    }

    public static bool ConfirmYesNo()
    {
        if (!TryGetYesNo(out var prompt))
        {
            return false;
        }

        prompt.Yes();
        return true;
    }

    private static bool TryGetYesNo(out AddonMaster.SelectYesno prompt)
    {
        if (DutyFinder.TryGetAddon(YesNoAddon, out var addon))
        {
            prompt = new AddonMaster.SelectYesno((nint)addon);
            return true;
        }

        prompt = null!;
        return false;
    }

    private static string FirstLine(string text)
    {
        var end = text.IndexOfAny(['\r', '\n']);
        return Flatten(end < 0 ? text : text[..end]);
    }

    private static string Flatten(string text) => text.Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
}

using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace RaidAutopilot.Core.Game;

internal static unsafe class GameActivity
{
    // The game counts only keyboard, mouse and gamepad input as activity, not what a plugin does with
    // the character: ten minutes without any and it expels the character from the duty, with a penalty.
    public static void MarkInput()
    {
        var timers = InputTimerModule.Instance();
        if (timers == null)
        {
            return;
        }

        timers->AfkTimer = 0;
        timers->ContentInputTimer = 0;
        timers->InputTimer = 0;
    }
}

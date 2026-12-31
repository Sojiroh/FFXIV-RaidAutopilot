using ECommons.Automation;
using RaidAutopilot.Core.Run;

namespace RaidAutopilot.Core.Game;

internal static class PartyChat
{
    // Says the text in party chat. False when there was nothing to say or the game refused it.
    public static bool Say(string? text)
    {
        if (PartyLine.Command(text) is not { } command)
        {
            return false;
        }

        try
        {
            // The game drops characters it does not allow in chat; sending the cleaned text keeps the rest.
            Chat.SendMessage(Chat.SanitiseText(command));
            return true;
        }
        catch (Exception exception)
        {
            RunLog.Error(exception, "Could not say the party line");
            return false;
        }
    }
}

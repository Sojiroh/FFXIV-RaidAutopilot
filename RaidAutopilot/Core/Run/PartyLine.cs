using System.Text;

namespace RaidAutopilot.Core.Run;

// Turns what the player typed in Settings into the chat command that says it to the party.
public static class PartyLine
{
    // What the text boxes accept; the game's own limit is on bytes and is applied below.
    public const int MaxLength = 200;

    private const string Channel = "/p ";
    private const int MaxBytes = 500;

    // Null when there is nothing to say.
    public static string? Command(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var line = text.ReplaceLineEndings(" ").Trim();
        // Cut whole characters, never half of a surrogate pair.
        if (line.Length > MaxLength)
        {
            line = line[..(char.IsHighSurrogate(line[MaxLength - 1]) ? MaxLength - 1 : MaxLength)];
        }
        while (Encoding.UTF8.GetByteCount(Channel) + Encoding.UTF8.GetByteCount(line) > MaxBytes)
        {
            line = line[..^(char.IsLowSurrogate(line[^1]) ? 2 : 1)];
        }

        return Channel + line.TrimEnd();
    }
}

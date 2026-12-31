using ECommons.DalamudServices;
using System.Threading;

namespace RaidAutopilot.Core;

public enum LogLevel : byte { Debug, Info, Warning, Error }

public readonly record struct LogLine(DateTime At, LogLevel Level, string Text);

// What the plugin did, kept for the Log tab so a report can be copied from the window.
// IPC continuations log off the framework thread, hence the lock.
public static class RunLog
{
    public const string Prefix = "[RA]";
    private const int Capacity = 800;

    private static readonly Lock gate = new();
    private static readonly Queue<LogLine> lines = new();
    private static int version;
    private static LogLevel? unseen;

    public static int Version => Volatile.Read(ref version);

    // The worst thing logged since the Log page was last looked at, when it is a warning or an error.
    public static LogLevel? Unseen
    {
        get
        {
            lock (gate)
            {
                return unseen;
            }
        }
    }

    public static void MarkSeen()
    {
        lock (gate)
        {
            unseen = null;
        }
    }

    public static void Debug(string text)
    {
        Svc.Log.Debug($"{Prefix} {text}");
        Push(LogLevel.Debug, text);
    }

    public static void Info(string text)
    {
        Svc.Log.Info($"{Prefix} {text}");
        Push(LogLevel.Info, text);
    }

    public static void Warning(string text)
    {
        Svc.Log.Warning($"{Prefix} {text}");
        Push(LogLevel.Warning, text);
    }

    public static void Error(Exception exception, string text)
    {
        Svc.Log.Error(exception, $"{Prefix} {text}");
        Push(LogLevel.Error, $"{text}: {exception.GetBaseException().Message}");
    }

    public static LogLine[] Snapshot()
    {
        lock (gate)
        {
            return [.. lines];
        }
    }

    public static void Clear()
    {
        lock (gate)
        {
            lines.Clear();
        }

        Interlocked.Increment(ref version);
    }

    private static void Push(LogLevel level, string text)
    {
        lock (gate)
        {
            if (lines.Count == Capacity)
            {
                lines.Dequeue();
            }

            lines.Enqueue(new LogLine(DateTime.Now, level, text));
            if (level >= LogLevel.Warning && (unseen is null || level > unseen))
            {
                unseen = level;
            }
        }

        Interlocked.Increment(ref version);
    }
}

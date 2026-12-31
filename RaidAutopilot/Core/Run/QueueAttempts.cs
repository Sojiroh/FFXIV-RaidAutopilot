namespace RaidAutopilot.Core.Run;

public enum QueueStep { Wait, Send, GiveUp }

// Asking the Duty Finder to register does not mean the server took it: the request can be refused
// (locked duty, item level, role) and the queue simply stays idle.
public sealed class QueueAttempts(int maxAttempts = 3, long confirmMs = 10_000)
{
    private int sent;
    private long? sentAt;

    public QueueStep Next(bool queueIdle, long nowMs)
    {
        if (!queueIdle)
        {
            Reset();
            return QueueStep.Wait;
        }

        if (sentAt is { } at && nowMs - at < confirmMs)
        {
            return QueueStep.Wait;
        }

        return sent >= maxAttempts ? QueueStep.GiveUp : QueueStep.Send;
    }

    public void Sent(long nowMs)
    {
        sent++;
        sentAt = nowMs;
    }

    public void Reset()
    {
        sent = 0;
        sentAt = null;
    }
}

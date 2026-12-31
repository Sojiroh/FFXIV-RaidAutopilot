namespace RaidAutopilot.Core.Combat;

public enum TankMode { Auto, OffTank, MainTank }

public enum StanceOrder { Keep, On, Off }

// Decides who holds the boss when the other tank is a stranger. Auto yields to any tank that
// already has stance and only takes the boss when nobody does.
public sealed class TankPolicy(double graceSeconds = 4)
{
    private bool holdingBoss;

    public bool HoldingBoss => holdingBoss;

    public void PullEnded() => holdingBoss = false;

    public StanceOrder Decide(TankMode mode, PartySnapshot party, double secondsInCombat)
    {
        switch (mode)
        {
            case TankMode.MainTank:
                return StanceOrder.On;
            case TankMode.OffTank:
                return StanceOrder.Off;
        }

        // Once this pull is ours, a second stance showing up late must not make both tanks drop it.
        if (holdingBoss)
        {
            return StanceOrder.On;
        }

        if (party.OtherTankHoldsStance)
        {
            return StanceOrder.Off;
        }

        if (!party.OtherTankAlive || secondsInCombat >= graceSeconds)
        {
            holdingBoss = true;
            return StanceOrder.On;
        }

        return StanceOrder.Keep;
    }
}

namespace RaidAutopilot.Core.Game;

public enum LootChoice { NeedIfPossible, Greed, Pass, Leave }

public enum RollAction { None, Need, Greed, Pass }

public static class LootPolicy
{
    // Passing on what cannot be rolled for is deliberate: the chest only pays out once everyone has answered.
    public static RollAction Decide(LootChoice choice, bool canNeed, bool canGreed) => choice switch
    {
        LootChoice.Leave => RollAction.None,
        LootChoice.Pass => RollAction.Pass,
        LootChoice.Greed => canGreed ? RollAction.Greed : RollAction.Pass,
        _ => canNeed ? RollAction.Need : canGreed ? RollAction.Greed : RollAction.Pass,
    };
}

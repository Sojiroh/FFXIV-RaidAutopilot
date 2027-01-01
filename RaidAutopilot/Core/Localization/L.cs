namespace RaidAutopilot.Core.Localization;

// Every string the player reads, with its key in Localization/<language>.json. Log lines are not
// here: they stay English so a copied log reads the same whatever language the reporter plays in.
internal static class L
{
    internal static class Plugin
    {
        public static readonly LocString CommandHelp = new("plugin.commandHelp", "Opens Raid Autopilot. Also: /ra start, stop, status, settings, log, about, reset.");
        public static readonly LocString RunStarted = new("plugin.runStarted", "Run started.");
        public static readonly LocString CannotStart = new("plugin.cannotStart", "Cannot start: {0}.");
        public static readonly LocString RunStopped = new("plugin.runStopped", "Run stopped.");
        public static readonly LocString NoRun = new("plugin.noRun", "No run in progress.");
        public static readonly LocPlural Status = new("plugin.status", "{1} ({0} duty cleared).", "{1} ({0} duties cleared).");
        public static readonly LocString Idle = new("plugin.idle", "Idle: {0}.");
        public static readonly LocString IdleReady = new("plugin.idleReady", "Idle: ready to start.");
    }

    internal static class Nav
    {
        public static readonly LocString Run = new("nav.run", "Run");
        public static readonly LocString Settings = new("nav.settings", "Settings");
    }

    internal static class Command
    {
        public static readonly LocString Open = new("command.open", "Opens this window");
        public static readonly LocString Start = new("command.start", "Starts a run with the goals ticked on the Run page");
        public static readonly LocString Stop = new("command.stop", "Stops the run");
        public static readonly LocString Status = new("command.status", "Prints what the run is doing");
        public static readonly LocString Pages = new("command.pages", "Open that page");
        public static readonly LocString Reset = new("command.reset", "Puts the window back on screen at its default size");
    }

    internal static class About
    {
        public static readonly LocString RealPeople = new("about.realPeople", "The other seven players in a duty are real people. Watch the first runs on each job, and stop the run if the character is not pulling its weight.");
    }

    internal static class Role
    {
        public static readonly LocString Tank = new("role.tank", "Tank");
        public static readonly LocString Healer = new("role.healer", "Healer");
        public static readonly LocString Dps = new("role.dps", "DPS");
        public static readonly LocString None = new("role.none", "no combat job");
    }

    internal static class Phase
    {
        public static readonly LocString Preparing = new("phase.preparing", "Preparing");
        public static readonly LocString InQueue = new("phase.inQueue", "In queue");
        public static readonly LocString WaitingPull = new("phase.waitingPull", "Waiting for the pull");
        public static readonly LocString Fighting = new("phase.fighting", "Fighting");
        public static readonly LocString Loot = new("phase.loot", "Loot");
        public static readonly LocString Leaving = new("phase.leaving", "Leaving");
    }

    // What the run is doing right now, one line.
    internal static class Status
    {
        public static readonly LocString NextQueue = new("status.nextQueue", "Next queue in {0}s");
        public static readonly LocString ChestPayout = new("status.chestPayout", "Waiting for the chest to pay out");
        public static readonly LocString Registering = new("status.registering", "Registering for {0}");
        public static readonly LocString InQueue = new("status.inQueue", "In queue for {0}");
        public static readonly LocString Roulette = new("status.roulette", "the Normal Raids roulette");
        public static readonly LocString AndMore = new("status.andMore", "{0} and {1} more");
        public static readonly LocString DutyReady = new("status.dutyReady", "Duty ready");
        public static readonly LocString Cutscene = new("status.cutscene", "Cutscene");
        public static readonly LocString Dead = new("status.dead", "Dead, waiting for a raise");
        public static readonly LocString Fighting = new("status.fighting", "Fighting in {0}");
        public static readonly LocString Pulling = new("status.pulling", "Pulling");
        public static readonly LocString WaitingPull = new("status.waitingPull", "Waiting for the pull");
        public static readonly LocString RollingLoot = new("status.rollingLoot", "Rolling on the loot");
        public static readonly LocString OpeningChest = new("status.openingChest", "Opening the chest");
        public static readonly LocString LootWaiting = new("status.lootWaiting", "Loot is waiting for your roll");
        public static readonly LocString WaitingChest = new("status.waitingChest", "Waiting for the chest");
        public static readonly LocString WaitingRolls = new("status.waitingRolls", "Waiting for the rolls to finish");
        public static readonly LocString Leaving = new("status.leaving", "Leaving the duty");
        public static readonly LocString NotPrepared = new("status.notPrepared", "{0} could not be prepared");
        public static readonly LocString NoHandover = new("status.noHandover", "{0} did not hand over its auto-rotation");
    }

    // Why a run cannot start.
    internal static class Blocker
    {
        public static readonly LocString NotInstalled = new("blocker.notInstalled", "{0} is not installed or not loaded");
        public static readonly LocString CharacterNotLoaded = new("blocker.characterNotLoaded", "Character not loaded");
        public static readonly LocString NeedCombatJob = new("blocker.needCombatJob", "Switch to a combat job first");
        public static readonly LocString NoGoal = new("blocker.noGoal", "Pick at least one goal");
        public static readonly LocString NotNormalRaid = new("blocker.notNormalRaid", "This duty is not a normal raid");
    }

    // Why a run ended.
    internal static class Stop
    {
        public static readonly LocString ByYou = new("stop.byYou", "Stopped by you");
        public static readonly LocString Unloaded = new("stop.unloaded", "Plugin unloaded");
        public static readonly LocString Error = new("stop.error", "Stopped after an unexpected error (see the log)");
        public static readonly LocString AfterDuty = new("stop.afterDuty", "Stopped after the duty, as asked");
        public static readonly LocString Penalty = new("stop.penalty", "Duty Finder penalty, {0} min left");
        public static readonly LocString NotCombatJob = new("stop.notCombatJob", "Not on a combat job any more");
        public static readonly LocString NothingLeft = new("stop.nothingLeft", "Nothing left that can be queued for");
        public static readonly LocString AllGoalsMet = new("stop.allGoalsMet", "All goals met");
        public static readonly LocString WrathTookBack = new("stop.wrathTookBack", "{0} took back control of its auto-rotation");
    }

    // Why the Duty Finder would turn the character away, written to follow a duty's name.
    internal static class Entry
    {
        public static readonly LocString CharacterNotLoaded = new("entry.characterNotLoaded", "character not loaded");
        public static readonly LocString NotUnlocked = new("entry.notUnlocked", "not unlocked");
        public static readonly LocString NeedsLevel = new("entry.needsLevel", "needs level {0}");
        public static readonly LocString NeedsItemLevel = new("entry.needsItemLevel", "needs item level {0}");
    }

    internal static class Goal
    {
        public static readonly LocString Roulette = new("goal.roulette", "Roulette");
        public static readonly LocString DailyRoulette = new("goal.dailyRoulette", "Daily roulette");
        public static readonly LocString WeeklyClear = new("goal.weeklyClear", "Weekly clear");
        public static readonly LocString Tomestones = new("goal.tomestones", "Tomestones");
        public static readonly LocString ChosenDuty = new("goal.chosenDuty", "Chosen duty");
        public static readonly LocPlural Duties = new("goal.duties", "{0} duty", "{0} duties");
        public static readonly LocString None = new("goal.none", "No goal picked");
    }

    internal static class Dock
    {
        public static readonly LocString Progress = new("dock.progress", "{0} cleared · {1}");
        public static readonly LocString FinishThenStop = new("dock.finishThenStop", "Finish, then stop");
        public static readonly LocString FinishDetail = new("dock.finishDetail", "Stops once the current duty is done");
        public static readonly LocString StoppingAfter = new("dock.stoppingAfter", "Stopping after this duty");
        public static readonly LocString KeepGoing = new("dock.keepGoing", "Click to keep going");
    }

    internal static class Run
    {
        public static readonly LocString PlayingAs = new("run.playingAs", "Playing as {0} · item level {1}");
        public static readonly LocString LastRun = new("run.lastRun", "{0} · Last run: {1}");
        public static readonly LocString LogIn = new("run.logIn", "Log in to a character to pick goals.");
        public static readonly LocString Goals = new("run.goals", "Goals, top to bottom");

        public static readonly LocString RouletteGoal = new("run.rouletteGoal", "Daily Normal Raids roulette");
        public static readonly LocString RouletteDetail = new("run.rouletteDetail", "Runs the roulette until today's bonus is claimed.");
        public static readonly LocString BonusClaimed = new("run.bonusClaimed", "Bonus claimed today.");
        public static readonly LocString BonusAvailable = new("run.bonusAvailable", "Today's bonus is still available.");

        public static readonly LocString WeeklyClearTier = new("run.weeklyClearTier", "Weekly clear: {0}");
        public static readonly LocString WeeklyDetail = new("run.weeklyDetail", "Clears each fight of the newest tier once a week.");
        public static readonly LocString FightDone = new("run.fightDone", "done");
        public static readonly LocString FightToDo = new("run.fightToDo", "to do");
        public static readonly LocString ForgetWeek = new("run.forgetWeek", "Forget this week's marks");

        public static readonly LocString TomestoneGoal = new("run.tomestoneGoal", "Tomestones up to the weekly cap");
        public static readonly LocString TomestoneDetail = new("run.tomestoneDetail", "Keeps queueing until this week's capped tomestones are all earned.");
        public static readonly LocString TomestonesThisWeek = new("run.tomestonesThisWeek", "{0} / {1} this week.");
        public static readonly LocString NoCappedTomestone = new("run.noCappedTomestone", "There is no capped tomestone right now.");
        public static readonly LocString EarnFrom = new("run.earnFrom", "Earn them from");
        public static readonly LocString SourceRoulette = new("run.sourceRoulette", "Normal Raids roulette");
        public static readonly LocString SourceDuty = new("run.sourceDuty", "A duty of my choice");
        public static readonly LocString TomestoneDuty = new("run.tomestoneDuty", "Tomestone duty");

        public static readonly LocString ChosenGoal = new("run.chosenGoal", "Duties of my choice");
        public static readonly LocString ChosenDetail = new("run.chosenDetail", "Registers for up to five duties together and runs whichever pops, after the goals above.");
        public static readonly LocString Duty = new("run.duty", "Duty");
        public static readonly LocString AnotherDuty = new("run.anotherDuty", "Another duty");
        public static readonly LocString PickDuty = new("run.pickDuty", "Pick a duty");
        public static readonly LocString AddDuty = new("run.addDuty", "Add a duty");
        public static readonly LocString Remove = new("run.remove", "Remove");
        public static readonly LocString FiveDuties = new("run.fiveDuties", "Five duties is as many as the Duty Finder takes at once.");
        public static readonly LocString Runs = new("run.runs", "Runs");
        public static readonly LocString RunsDetail = new("run.runsDetail", "Counts every duty cleared for this goal. 0 keeps going until you stop it.");

        public static readonly LocString Loot = new("run.loot", "Loot");
        public static readonly LocString SkipLoot = new("run.skipLoot", "Skip the loot");
        public static readonly LocString SkipLootDetail = new("run.skipLootDetail", "Leaves as soon as the fight ends. Whatever the chest held is forfeited.");

        public static readonly LocString Running = new("run.running", "Running");
        public static readonly LocString Working = new("run.working", "Working");
        public static readonly LocString AnyOf = new("run.anyOf", "Any of {0} duties");
        public static readonly LocString ClearedRing = new("run.clearedRing", "cleared");
        public static readonly LocString StoppingAfterDuty = new("run.stoppingAfterDuty", "stopping after this duty");
        public static readonly LocString TileCleared = new("run.tileCleared", "Cleared");
        public static readonly LocString TilePerHour = new("run.tilePerHour", "Per hour");
        public static readonly LocString TileElapsed = new("run.tileElapsed", "Elapsed");
    }

    internal static class Settings
    {
        public static readonly LocString Subtitle = new("settings.subtitle", "How the character plays, what it does with loot and how the run is paced.");

        public static readonly LocString TankWho = new("settings.tankWho", "Who holds the boss");
        public static readonly LocString TankWhoDetail = new("settings.tankWhoDetail", "Automatic drops stance when another tank already has it, and takes the boss when nobody does.");
        public static readonly LocString TankAuto = new("settings.tankAuto", "Automatic");
        public static readonly LocString TankOff = new("settings.tankOff", "Always off-tank");
        public static readonly LocString TankMain = new("settings.tankMain", "Always main tank");
        public static readonly LocString TankPull = new("settings.tankPull", "Pull if nobody has after");
        public static readonly LocString TankPullDetail = new("settings.tankPullDetail", "Only as a tank, once the duty has started and the whole party is alive and gathered. 0 never pulls.");

        public static readonly LocString Raising = new("settings.raising", "Raising");
        public static readonly LocString RaisingDetail = new("settings.raisingDetail", "Applies from the next run. Wrath Combo only knows raising on or off, so Swiftcast only and Hardcast too are the same to it.");
        public static readonly LocString RaiseSwift = new("settings.raiseSwift", "Swiftcast only");
        public static readonly LocString RaiseHard = new("settings.raiseHard", "Hardcast too");
        public static readonly LocString RaiseNever = new("settings.raiseNever", "Never");

        public static readonly LocString Rotation = new("settings.rotation", "Rotation");
        public static readonly LocString RotationFrom = new("settings.rotationFrom", "Rotation comes from");
        public static readonly LocString RotationDetail = new("settings.rotationDetail", "Wrath Combo plays the job while Boss Mod still moves the character and, on a tank, still decides the stance. Applies from the next run.");

        public static readonly LocString PartyChat = new("settings.partyChat", "Party chat");
        public static readonly LocString Greet = new("settings.greet", "Greet the party on entering");
        public static readonly LocString GreetDetail = new("settings.greetDetail", "Said once in party chat a few seconds after arriving, unless the fight has already started.");
        public static readonly LocString Greeting = new("settings.greeting", "Greeting");
        public static readonly LocString SayGoodbye = new("settings.sayGoodbye", "Say goodbye after the fight");
        public static readonly LocString SayGoodbyeDetail = new("settings.sayGoodbyeDetail", "Said once in party chat when the duty is cleared, before leaving.");
        public static readonly LocString Goodbye = new("settings.goodbye", "Goodbye");

        public static readonly LocString WeeklyLoot = new("settings.weeklyLoot", "Weekly-limited loot");
        public static readonly LocString WeeklyLootDetail = new("settings.weeklyLootDetail", "Loot the game only lets you win once a week.");
        public static readonly LocString OtherLoot = new("settings.otherLoot", "Everything else");
        public static readonly LocString OtherLootDetail = new("settings.otherLootDetail", "Gear, orchestrion rolls, minions and cards.");
        public static readonly LocString LootNeed = new("settings.lootNeed", "Need, else Greed");
        public static readonly LocString LootGreed = new("settings.lootGreed", "Greed");
        public static readonly LocString LootPass = new("settings.lootPass", "Pass");
        public static readonly LocString LootLeave = new("settings.lootLeave", "Leave it for me");
        public static readonly LocString LootWait = new("settings.lootWait", "Wait for the other rolls");
        public static readonly LocString LootWaitDetail = new("settings.lootWaitDetail", "How long to stay for a weekly-limited roll to be decided before leaving.");
        public static readonly LocString LootTries = new("settings.lootTries", "Tries per fight for a weekly reward");
        public static readonly LocString LootTriesDetail = new("settings.lootTriesDetail", "A lost roll means running the fight again. 0 never gives up.");

        public static readonly LocString Pacing = new("settings.pacing", "Pacing");
        public static readonly LocString Requeue = new("settings.requeue", "Pause before the next queue");
        public static readonly LocString RequeueDetail = new("settings.requeueDetail", "A random wait in this range after leaving a duty.");
        public static readonly LocString LeavePause = new("settings.leavePause", "Pause before leaving a cleared duty");
        public static readonly LocString LeavePauseDetail = new("settings.leavePauseDetail", "A random wait in this range once the loot is dealt with.");
        public static readonly LocString Withdraw = new("settings.withdraw", "Leave the queue when the run is stopped");

        public static readonly LocString Needs = new("settings.needs", "Needs");
        public static readonly LocString NeedFight = new("settings.needFight", "Plays the fight: rotation, targeting, movement and mechanics.");
        public static readonly LocString NeedWalk = new("settings.needWalk", "Walks the character to the party and to the chest.");
        public static readonly LocString LootRolling = new("settings.lootRolling", "Loot rolling");
        public static readonly LocString NeedLoot = new("settings.needLoot", "Without it, loot waits for your own roll.");
        public static readonly LocString NeedWrath = new("settings.needWrath", "Plays the rotation when picked under Rotation.");
        public static readonly LocString StateReady = new("settings.stateReady", "Ready");
        public static readonly LocString StateMissing = new("settings.stateMissing", "Missing");
        public static readonly LocString StateUnavailable = new("settings.stateUnavailable", "Unavailable");
    }
}

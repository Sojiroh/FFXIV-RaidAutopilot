using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Run;
using RaidAutopilot.Windows.Components;
using RaidAutopilot.Windows.Sections;
using Dalamud.Interface.Utility.Raii;

namespace RaidAutopilot.Windows.Pages;

internal sealed class SettingsPage
{
    private static readonly string[] tankModes = ["Automatic", "Always off-tank", "Always main tank"];
    private static readonly string[] raiseModes = ["Swiftcast only", "Hardcast too", "Never"];
    private static readonly string[] rotationSources = ["Boss Mod", "Wrath Combo"];
    private static readonly string[] lootChoices = ["Need, else Greed", "Greed", "Pass", "Leave it for me"];

    public void Draw(Plugin plugin)
    {
        PageHeader.Draw("Settings", "How the character plays, what it does with loot and how the run is paced.");

        DrawRoles(plugin.Controller.Running);
        DrawPartyChat();
        DrawLoot();
        DrawPacing();
        DrawWindow();
        DrawNeeds(plugin);
    }

    private static void DrawRoles(bool running)
    {
        using (SettingsGroup.Begin("Tank"))
        {
            SettingsRow.Draw("Who holds the boss",
                "Automatic drops stance when another tank already has it, and takes the boss when nobody does.",
                SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice(Plugin.Cfg, "##ra_tank_mode", tankModes,
                    static () => (int)Plugin.Cfg.TankMode, static value => Plugin.Cfg.TankMode = (TankMode)value));

            SettingsRow.Draw("Pull if nobody has after",
                "Only as a tank, once the duty has started and the whole party is alive and gathered. 0 never pulls.",
                SettingsControls.RowSliderWidth,
                static () => SettingsControls.DrawIntSlider(Plugin.Cfg, "##ra_tank_pull",
                    static () => Plugin.Cfg.TankPullAfterSeconds, static value => Plugin.Cfg.TankPullAfterSeconds = value, 0, 120));
        }

        // Both are fixed when a run starts: the preset is built and Wrath is set up then.
        using (SettingsGroup.Begin("Healer"))
        using (ImRaii.Disabled(running))
        {
            SettingsRow.Draw("Raising", "Applies from the next run. Wrath Combo only knows raising on or off, so Swiftcast only and Hardcast too are the same to it.",
                SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice(Plugin.Cfg, "##ra_raise_mode", raiseModes,
                    static () => (int)Plugin.Cfg.RaiseMode, static value => Plugin.Cfg.RaiseMode = (RaiseMode)value));
        }

        using (SettingsGroup.Begin("Rotation"))
        using (ImRaii.Disabled(running))
        {
            SettingsRow.Draw("Rotation comes from",
                "Wrath Combo plays the job while Boss Mod still moves the character and, on a tank, still decides the stance. Applies from the next run.",
                SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice(Plugin.Cfg, "##ra_rotation_source", rotationSources,
                    static () => (int)Plugin.Cfg.Rotation, static value => Plugin.Cfg.Rotation = (RotationSource)value));
        }
    }

    private static void DrawPartyChat()
    {
        var config = Plugin.Cfg;
        using var group = SettingsGroup.Begin("Party chat");

        SettingsRow.Draw("Greet the party on entering", "Said once in party chat a few seconds after arriving, unless the fight has already started.",
            SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(Plugin.Cfg, static () => Plugin.Cfg.GreetOnEntry, static value => Plugin.Cfg.GreetOnEntry = value, "##ra_greet"),
            SettingsRow.ToggleHeight);
        if (config.GreetOnEntry)
        {
            SettingsRow.Draw("Greeting", null, SettingsControls.TextWidth,
                static () => SettingsControls.DrawText(Plugin.Cfg, "##ra_greeting_text", "Hello!",
                    static () => Plugin.Cfg.GreetingText, static value => Plugin.Cfg.GreetingText = value, PartyLine.MaxLength));
        }

        SettingsRow.Draw("Say goodbye after the fight", "Said once in party chat when the duty is cleared, before leaving.",
            SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(Plugin.Cfg, static () => Plugin.Cfg.SayGoodbye, static value => Plugin.Cfg.SayGoodbye = value, "##ra_goodbye"),
            SettingsRow.ToggleHeight);
        if (config.SayGoodbye)
        {
            SettingsRow.Draw("Goodbye", null, SettingsControls.TextWidth,
                static () => SettingsControls.DrawText(Plugin.Cfg, "##ra_goodbye_text", "Thanks for the run!",
                    static () => Plugin.Cfg.GoodbyeText, static value => Plugin.Cfg.GoodbyeText = value, PartyLine.MaxLength));
        }
    }

    private static void DrawLoot()
    {
        using var group = SettingsGroup.Begin("Loot");

        SettingsRow.Draw("Weekly-limited loot", "Loot the game only lets you win once a week.", SettingsControls.RowComboWidth,
            static () => SettingsControls.DrawChoice(Plugin.Cfg, "##ra_loot_weekly", lootChoices,
                static () => (int)Plugin.Cfg.WeeklyLoot, static value => Plugin.Cfg.WeeklyLoot = (LootChoice)value));

        SettingsRow.Draw("Everything else", "Gear, orchestrion rolls, minions and cards.", SettingsControls.RowComboWidth,
            static () => SettingsControls.DrawChoice(Plugin.Cfg, "##ra_loot_other", lootChoices,
                static () => (int)Plugin.Cfg.OtherLoot, static value => Plugin.Cfg.OtherLoot = (LootChoice)value));

        SettingsRow.Draw("Wait for the other rolls", "How long to stay for a weekly-limited roll to be decided before leaving.",
            SettingsControls.RowSliderWidth,
            static () => SettingsControls.DrawIntSlider(Plugin.Cfg, "##ra_loot_settle",
                static () => Plugin.Cfg.LootSettleSeconds, static value => Plugin.Cfg.LootSettleSeconds = value, 0, 300));

        SettingsRow.Draw("Tries per fight for a weekly reward", "A lost roll means running the fight again. 0 never gives up.",
            SettingsControls.RowSliderWidth,
            static () => SettingsControls.DrawIntSlider(Plugin.Cfg, "##ra_loot_tries",
                static () => Plugin.Cfg.MaxRunsPerTokenDuty, static value => Plugin.Cfg.MaxRunsPerTokenDuty = value, 0, 20, "%d"));
    }

    private static void DrawPacing()
    {
        using var group = SettingsGroup.Begin("Pacing");

        SettingsRow.Draw("Pause before the next queue", "A random wait in this range after leaving a duty.", SettingsControls.RangeInlineWidth(),
            static () => SettingsControls.DrawRangeInline(Plugin.Cfg, "##ra_requeue_min", "##ra_requeue_max",
                static () => Plugin.Cfg.RequeueMinSeconds, static value => Plugin.Cfg.RequeueMinSeconds = value,
                static () => Plugin.Cfg.RequeueMaxSeconds, static value => Plugin.Cfg.RequeueMaxSeconds = value, 600));

        SettingsRow.Draw("Pause before leaving a cleared duty", "A random wait in this range once the loot is dealt with.", SettingsControls.RangeInlineWidth(),
            static () => SettingsControls.DrawRangeInline(Plugin.Cfg, "##ra_leave_min", "##ra_leave_max",
                static () => Plugin.Cfg.LeaveMinSeconds, static value => Plugin.Cfg.LeaveMinSeconds = value,
                static () => Plugin.Cfg.LeaveMaxSeconds, static value => Plugin.Cfg.LeaveMaxSeconds = value, 120));

        SettingsRow.Draw("Leave the queue when the run is stopped", null, SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(Plugin.Cfg, static () => Plugin.Cfg.WithdrawOnStop, static value => Plugin.Cfg.WithdrawOnStop = value, "##ra_withdraw"),
            SettingsRow.ToggleHeight);
    }

    private static void DrawWindow()
    {
        using var group = SettingsGroup.Begin("Window");

        SettingsRow.Draw("Drag the window from anywhere", "Off, only the header bar moves it.", SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(Plugin.Cfg, static () => Plugin.Cfg.DragWindowFromAnywhere, static value => Plugin.Cfg.DragWindowFromAnywhere = value, "##ra_drag_anywhere"),
            SettingsRow.ToggleHeight);
    }

    private static void DrawNeeds(Plugin plugin)
    {
        using var group = SettingsGroup.Begin("Needs");

        Requirement(plugin.Backend.Name, "Plays the fight: rotation, targeting, movement and mechanics.", plugin.Backend.Available, required: true);
        Requirement("MappingTheRealm", "Walks the character to the party and to the chest.", plugin.Navigator.Available, required: true);
        Requirement("Loot rolling", "Without it, loot waits for your own roll.", LootRoller.Available, required: false);
        Requirement(plugin.Wrath.Name, "Plays the rotation when picked under Rotation.", plugin.Wrath.Available,
            required: Plugin.Cfg.Rotation == RotationSource.Wrath);
    }

    private static void Requirement(string name, string purpose, bool present, bool required)
    {
        var accent = present ? Styling.AccentMint : required ? Styling.AccentRose : Styling.AccentAmber;
        SettingsControls.DrawValue(name, purpose, present ? "Ready" : required ? "Missing" : "Unavailable", accent);
    }
}

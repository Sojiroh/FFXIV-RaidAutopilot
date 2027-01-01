using RaidAutopilot.Core.Combat;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Ipc;
using RaidAutopilot.Core.Run;
using AutopilotUI.Components;
using RaidAutopilot.Windows.Sections;
using Dalamud.Interface.Utility.Raii;

namespace RaidAutopilot.Windows.Pages;

internal sealed class SettingsPage
{
    private static readonly LocLabels tankModes = new(L.Settings.TankAuto, L.Settings.TankOff, L.Settings.TankMain);
    private static readonly LocLabels raiseModes = new(L.Settings.RaiseSwift, L.Settings.RaiseHard, L.Settings.RaiseNever);
    private static readonly LocLabels lootChoices = new(L.Settings.LootNeed, L.Settings.LootGreed, L.Settings.LootPass, L.Settings.LootLeave);

    // Names of other plugins, the same in every language.
    private static readonly string[] rotationSources = ["Boss Mod", "Wrath Combo"];

    public void Draw(Plugin plugin)
    {
        PageHeader.Draw(Loc.T(L.Nav.Settings), Loc.T(L.Settings.Subtitle));

        DrawRoles(plugin.Controller.Running);
        DrawPartyChat();
        DrawLoot();
        DrawPacing();
        SettingsControls.DrawWindowGroup();
        DrawNeeds(plugin);
    }

    private static void DrawRoles(bool running)
    {
        using (SettingsGroup.Begin(Loc.T(L.Role.Tank)))
        {
            SettingsRow.Draw(Loc.T(L.Settings.TankWho), Loc.T(L.Settings.TankWhoDetail),
                SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice("##ra_tank_mode", tankModes.Current,
                    static () => (int)Plugin.Cfg.TankMode, static value => Plugin.Cfg.TankMode = (TankMode)value));

            SettingsRow.Draw(Loc.T(L.Settings.TankPull), Loc.T(L.Settings.TankPullDetail),
                SettingsControls.RowSliderWidth,
                static () => SettingsControls.DrawIntSlider("##ra_tank_pull",
                    static () => Plugin.Cfg.TankPullAfterSeconds, static value => Plugin.Cfg.TankPullAfterSeconds = value, 0, 120));
        }

        // Both are fixed when a run starts: the preset is built and Wrath is set up then.
        using (SettingsGroup.Begin(Loc.T(L.Role.Healer)))
        using (ImRaii.Disabled(running))
        {
            SettingsRow.Draw(Loc.T(L.Settings.Raising), Loc.T(L.Settings.RaisingDetail),
                SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice("##ra_raise_mode", raiseModes.Current,
                    static () => (int)Plugin.Cfg.RaiseMode, static value => Plugin.Cfg.RaiseMode = (RaiseMode)value));
        }

        using (SettingsGroup.Begin(Loc.T(L.Settings.Rotation)))
        using (ImRaii.Disabled(running))
        {
            SettingsRow.Draw(Loc.T(L.Settings.RotationFrom), Loc.T(L.Settings.RotationDetail),
                SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice("##ra_rotation_source", rotationSources,
                    static () => (int)Plugin.Cfg.Rotation, static value => Plugin.Cfg.Rotation = (RotationSource)value));
        }
    }

    private static void DrawPartyChat()
    {
        var config = Plugin.Cfg;
        using var group = SettingsGroup.Begin(Loc.T(L.Settings.PartyChat));

        SettingsRow.Draw(Loc.T(L.Settings.Greet), Loc.T(L.Settings.GreetDetail),
            SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.GreetOnEntry, static value => Plugin.Cfg.GreetOnEntry = value, "##ra_greet"),
            SettingsRow.ToggleHeight);
        if (config.GreetOnEntry)
        {
            SettingsRow.Draw(Loc.T(L.Settings.Greeting), null, SettingsControls.TextWidth,
                static () => SettingsControls.DrawText("##ra_greeting_text", "Hello!",
                    static () => Plugin.Cfg.GreetingText, static value => Plugin.Cfg.GreetingText = value, PartyLine.MaxLength));
        }

        SettingsRow.Draw(Loc.T(L.Settings.SayGoodbye), Loc.T(L.Settings.SayGoodbyeDetail),
            SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.SayGoodbye, static value => Plugin.Cfg.SayGoodbye = value, "##ra_goodbye"),
            SettingsRow.ToggleHeight);
        if (config.SayGoodbye)
        {
            SettingsRow.Draw(Loc.T(L.Settings.Goodbye), null, SettingsControls.TextWidth,
                static () => SettingsControls.DrawText("##ra_goodbye_text", "Thanks for the run!",
                    static () => Plugin.Cfg.GoodbyeText, static value => Plugin.Cfg.GoodbyeText = value, PartyLine.MaxLength));
        }
    }

    private static void DrawLoot()
    {
        using var group = SettingsGroup.Begin(Loc.T(L.Run.Loot));

        SettingsRow.Draw(Loc.T(L.Settings.WeeklyLoot), Loc.T(L.Settings.WeeklyLootDetail), SettingsControls.RowComboWidth,
            static () => SettingsControls.DrawChoice("##ra_loot_weekly", lootChoices.Current,
                static () => (int)Plugin.Cfg.WeeklyLoot, static value => Plugin.Cfg.WeeklyLoot = (LootChoice)value));

        SettingsRow.Draw(Loc.T(L.Settings.OtherLoot), Loc.T(L.Settings.OtherLootDetail), SettingsControls.RowComboWidth,
            static () => SettingsControls.DrawChoice("##ra_loot_other", lootChoices.Current,
                static () => (int)Plugin.Cfg.OtherLoot, static value => Plugin.Cfg.OtherLoot = (LootChoice)value));

        SettingsRow.Draw(Loc.T(L.Settings.LootWait), Loc.T(L.Settings.LootWaitDetail),
            SettingsControls.RowSliderWidth,
            static () => SettingsControls.DrawIntSlider("##ra_loot_settle",
                static () => Plugin.Cfg.LootSettleSeconds, static value => Plugin.Cfg.LootSettleSeconds = value, 0, 300));

        SettingsRow.Draw(Loc.T(L.Settings.LootTries), Loc.T(L.Settings.LootTriesDetail),
            SettingsControls.RowSliderWidth,
            static () => SettingsControls.DrawIntSlider("##ra_loot_tries",
                static () => Plugin.Cfg.MaxRunsPerTokenDuty, static value => Plugin.Cfg.MaxRunsPerTokenDuty = value, 0, 20, "%d"));
    }

    private static void DrawPacing()
    {
        using var group = SettingsGroup.Begin(Loc.T(L.Settings.Pacing));

        SettingsRow.Draw(Loc.T(L.Settings.Requeue), Loc.T(L.Settings.RequeueDetail), SettingsControls.RangeInlineWidth(),
            static () => SettingsControls.DrawRangeInline("##ra_requeue_min", "##ra_requeue_max",
                static () => Plugin.Cfg.RequeueMinSeconds, static value => Plugin.Cfg.RequeueMinSeconds = value,
                static () => Plugin.Cfg.RequeueMaxSeconds, static value => Plugin.Cfg.RequeueMaxSeconds = value, 600));

        SettingsRow.Draw(Loc.T(L.Settings.LeavePause), Loc.T(L.Settings.LeavePauseDetail), SettingsControls.RangeInlineWidth(),
            static () => SettingsControls.DrawRangeInline("##ra_leave_min", "##ra_leave_max",
                static () => Plugin.Cfg.LeaveMinSeconds, static value => Plugin.Cfg.LeaveMinSeconds = value,
                static () => Plugin.Cfg.LeaveMaxSeconds, static value => Plugin.Cfg.LeaveMaxSeconds = value, 120));

        SettingsRow.Draw(Loc.T(L.Settings.Withdraw), null, SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.WithdrawOnStop, static value => Plugin.Cfg.WithdrawOnStop = value, "##ra_withdraw"),
            SettingsRow.ToggleHeight);
    }

    private static void DrawNeeds(Plugin plugin)
    {
        using var group = SettingsGroup.Begin(Loc.T(L.Settings.Needs));

        Requirement(plugin.Backend.Name, L.Settings.NeedFight, plugin.Backend.Available, required: true);
        Requirement(Navigator.Name, L.Settings.NeedWalk, plugin.Navigator.Available, required: true);
        Requirement(Loc.T(L.Settings.LootRolling), L.Settings.NeedLoot, LootRoller.Available, required: false);
        Requirement(plugin.Wrath.Name, L.Settings.NeedWrath, plugin.Wrath.Available,
            required: Plugin.Cfg.Rotation == RotationSource.Wrath);
    }

    private static void Requirement(string name, LocString purpose, bool present, bool required)
    {
        var accent = present ? Styling.AccentMint : required ? Styling.AccentRose : Styling.AccentAmber;
        var state = present ? L.Settings.StateReady : required ? L.Settings.StateMissing : L.Settings.StateUnavailable;
        SettingsControls.DrawValue(name, Loc.T(purpose), Loc.T(state), accent);
    }
}

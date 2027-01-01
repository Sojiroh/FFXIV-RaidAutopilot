using RaidAutopilot.Core.Duties;
using RaidAutopilot.Core.Game;
using RaidAutopilot.Core.Run;
using AutopilotUI.Components;
using AutopilotUI.Shell;
using RaidAutopilot.Windows.Sections;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using System.Numerics;

namespace RaidAutopilot.Windows.Pages;

internal sealed class RunPage
{
    private const int RefreshMs = 500;
    private const float SwitchRevealMs = 320f;
    private const float PadX = 18f;
    private const float RemoveButton = 26f;

    private static readonly LocLabels tomestoneSources = new(L.Run.SourceRoulette, L.Run.SourceDuty);

    // What the page says about the character, read from the game twice a second instead of every frame.
    private long refreshedAt;
    private bool characterReady;
    private string playingAs = string.Empty;
    private string rouletteNote = string.Empty;
    private string tierLabel = string.Empty;
    private string tierNote = string.Empty;
    private string tomestoneNote = string.Empty;
    private string tomestoneTile = "–";
    private bool anyFightDone;
    private readonly List<(uint Id, string Label)> chosenDuties = [];

    // The row being drawn, so the remove button's callback needs no closure.
    private static uint rowDuty;
    private static uint removedDuty;
    private static bool dutyAdded;

    public void Draw(Plugin plugin)
    {
        Refresh();
        var controller = plugin.Controller;
        using var reveal = Motion.PushSwitch("##ra_run_state", controller.Running, SwitchRevealMs);
        if (controller.Running)
        {
            DrawRunning(controller);
        }
        else
        {
            DrawIdle(plugin);
        }
    }

    private void Refresh()
    {
        var now = Environment.TickCount64;
        if (now - refreshedAt < RefreshMs)
        {
            return;
        }

        refreshedAt = now;
        characterReady = PlayerInfo.Ready;
        if (!characterReady)
        {
            return;
        }

        playingAs = Loc.T(L.Run.PlayingAs, RunStatus.RoleName(PlayerInfo.Role), PlayerInfo.ItemLevel);
        rouletteNote = Loc.T(DutyFinder.RouletteDoneToday() ? L.Run.BonusClaimed : L.Run.BonusAvailable);

        var (earned, cap) = PlayerInfo.WeeklyTomestones();
        tomestoneNote = cap > 0 ? Loc.T(L.Run.TomestonesThisWeek, earned, cap) : Loc.T(L.Run.NoCappedTomestone);
        tomestoneTile = cap > 0 ? $"{earned} / {cap}" : "–";

        chosenDuties.Clear();
        foreach (var id in Plugin.Cfg.SpecificDutyIds)
        {
            if (DutyCatalog.ById(id) is { } duty)
            {
                chosenDuties.Add((id, PlayerInfo.CannotEnter(duty) is { } locked ? $"{duty.Name} ({locked.Shown})" : duty.Name));
            }
        }

        if (RaidTiers.Newest(DutyCatalog.Tiers) is not { } tier)
        {
            tierLabel = Loc.T(L.Goal.WeeklyClear);
            return;
        }

        var done = WeeklyLedger.Done(Plugin.Cfg.Weeks, PlayerInfo.CharacterId, DateTime.UtcNow);
        var shared = RaidTiers.SharedName(tier.Duties.Select(duty => duty.Name).ToList());
        tierLabel = Loc.T(L.Run.WeeklyClearTier, tier.Name);
        tierNote = string.Join(" · ", tier.Duties.Select(duty =>
        {
            var name = duty.Name.StartsWith(shared, StringComparison.Ordinal) && duty.Name.Length > shared.Length
                ? duty.Name[shared.Length..].Trim()
                : duty.Name;
            var state = done.Contains(duty.Id) ? Loc.T(L.Run.FightDone) : PlayerInfo.CannotEnter(duty)?.Shown ?? Loc.T(L.Run.FightToDo);
            return $"{name} {state}";
        }));
        anyFightDone = done.Count > 0;
    }

    private void DrawIdle(Plugin plugin)
    {
        var info = RunStatus.Resolve(plugin);
        PageHeader.Draw($"{info.Title}.", info.Detail, info.Kind == StatusKind.Ready ? null : info.AccentSoft);

        if (!characterReady)
        {
            SettingsGroup.Footnote(Loc.T(L.Run.LogIn));
            return;
        }

        using (Fonts.PushCaption())
        {
            var last = plugin.Controller.LastStop;
            TextDraw.Hint(last == null ? playingAs : Loc.T(L.Run.LastRun, playingAs, last));
        }

        Styling.VSpace(10f);
        DrawGoals();
        DrawLoot();
    }

    private void DrawGoals()
    {
        var config = Plugin.Cfg;
        using var group = SettingsGroup.Begin(Loc.T(L.Run.Goals));

        SettingsRow.Draw(Loc.T(L.Run.RouletteGoal), Loc.T(L.Run.RouletteDetail), SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.DailyRoulette, static value => Plugin.Cfg.DailyRoulette = value, "##ra_goal_roulette"),
            SettingsRow.ToggleHeight);
        SettingsRow.Caption(rouletteNote);

        SettingsRow.Draw(tierLabel, Loc.T(L.Run.WeeklyDetail), SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.WeeklyTokens, static value => Plugin.Cfg.WeeklyTokens = value, "##ra_goal_weekly"),
            SettingsRow.ToggleHeight);
        SettingsRow.Caption(tierNote);
        if (anyFightDone && PillButton.Draw("##ra_forget_week", Loc.T(L.Run.ForgetWeek), Styling.AccentAmber, PillButton.Emphasis.Ghost, FontAwesomeIcon.Undo)
            && WeeklyLedger.Forget(config.Weeks, PlayerInfo.CharacterId))
        {
            config.Save();
            refreshedAt = 0;
        }

        SettingsRow.Draw(Loc.T(L.Run.TomestoneGoal), Loc.T(L.Run.TomestoneDetail), SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.Tomestones, static value => Plugin.Cfg.Tomestones = value, "##ra_goal_tomestones"),
            SettingsRow.ToggleHeight);
        SettingsRow.Caption(tomestoneNote);
        if (config.Tomestones)
        {
            SettingsRow.Draw(Loc.T(L.Run.EarnFrom), null, SettingsControls.RowComboWidth,
                static () => SettingsControls.DrawChoice("##ra_tomestone_source", tomestoneSources.Current,
                    static () => (int)Plugin.Cfg.TomestoneSource, static value => Plugin.Cfg.TomestoneSource = (TomestoneSource)value));
            if (config.TomestoneSource == TomestoneSource.Duty)
            {
                SettingsRow.Draw(Loc.T(L.Run.TomestoneDuty), null, DutyPicker.ComboWidth,
                    static () => DutyPicker.Draw("##ra_tomestone_duty", static () => Plugin.Cfg.TomestoneDutyId, static value => Plugin.Cfg.TomestoneDutyId = value));
            }
        }

        SettingsRow.Draw(Loc.T(L.Run.ChosenGoal), Loc.T(L.Run.ChosenDetail), SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.SpecificDuty, static value => Plugin.Cfg.SpecificDuty = value, "##ra_goal_duty"),
            SettingsRow.ToggleHeight);
        if (config.SpecificDuty)
        {
            DrawChosenDuties(config);
            SettingsRow.Draw(Loc.T(L.Run.Runs), Loc.T(L.Run.RunsDetail), Stepper.DefaultWidth, static () =>
            {
                var runs = Plugin.Cfg.SpecificRuns;
                if (Stepper.Draw("##ra_specific_runs", ref runs, 1, 0, 999, "%d"))
                {
                    Plugin.Cfg.SpecificRuns = runs;
                    Plugin.Cfg.SaveSoon();
                }
            });
        }
    }

    private void DrawChosenDuties(Configuration config)
    {
        removedDuty = 0;
        foreach (var (id, label) in chosenDuties)
        {
            rowDuty = id;
            SettingsRow.Draw(label, null, RemoveButton, static () =>
            {
                ImGui.PushID((int)rowDuty);
                if (IconButton.Draw(FontAwesomeIcon.Times, "##ra_remove_duty", RemoveButton * ImGuiHelpers.GlobalScale, Styling.AccentRose, Loc.T(L.Run.Remove)))
                {
                    removedDuty = rowDuty;
                }

                ImGui.PopID();
            }, RemoveButton);
        }

        if (removedDuty != 0 && config.SpecificDutyIds.Remove(removedDuty))
        {
            config.Save();
            refreshedAt = 0;
        }

        if (config.SpecificDutyIds.Count >= DutySet.Capacity)
        {
            SettingsRow.Note(Loc.T(L.Run.FiveDuties));
            return;
        }

        SettingsRow.Draw(Loc.T(chosenDuties.Count == 0 ? L.Run.Duty : L.Run.AnotherDuty), null, DutyPicker.ComboWidth, static () =>
        {
            var picked = DutyPicker.DrawAdd("##ra_add_duty");
            if (picked != 0 && !Plugin.Cfg.SpecificDutyIds.Contains(picked))
            {
                Plugin.Cfg.SpecificDutyIds.Add(picked);
                Plugin.Cfg.Save();
                dutyAdded = true;
            }
        });
        if (dutyAdded)
        {
            dutyAdded = false;
            refreshedAt = 0;
        }
    }

    // Outside the goals because it stays live during a run, chest on screen included.
    private static void DrawLoot()
    {
        using var group = SettingsGroup.Begin(Loc.T(L.Run.Loot));
        SettingsRow.Draw(Loc.T(L.Run.SkipLoot), Loc.T(L.Run.SkipLootDetail), SettingsControls.ToggleWidth,
            static () => SettingsControls.DrawToggle(static () => Plugin.Cfg.SkipLoot, static value => Plugin.Cfg.SkipLoot = value, "##ra_skip_loot"),
            SettingsRow.ToggleHeight);
    }

    private void DrawRunning(RunController controller)
    {
        var (accent, accentSoft, label) = RunStatus.Palette(controller.Phase);

        DrawHeaderStrip(controller, accent, accentSoft);
        Styling.VSpace(6f);
        DrawHeroCard(controller, accent, accentSoft, label);
        Styling.VSpace(10f);
        DrawStatTiles(controller);
        Styling.VSpace(16f);
        DrawLoot();
    }

    private static void DrawHeaderStrip(RunController controller, Vector4 accent, Vector4 accentSoft)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var dl = ImGui.GetWindowDrawList();
        var origin = ImGui.GetCursorScreenPos();
        var avail = ImGui.GetContentRegionAvail().X;
        var lineHeight = ImGui.GetTextLineHeight();
        var midY = origin.Y + lineHeight * 0.5f;

        var radius = 4f * scale;
        Paint.Dot(dl, new Vector2(origin.X + radius + 3f * scale, midY), radius,
            Styling.PulseColor(accent, accentSoft, Styling.PulseMedium));

        var status = Loc.T(L.Run.Running);
        var statusSize = TextDraw.SmallCapsSize(status);
        TextDraw.SmallCaps(status, new Vector2(origin.X + radius * 2f + 12f * scale, midY - statusSize.Y * 0.5f), Styling.TextSecondary);

        if (controller.Target is { } target)
        {
            var goal = RunStatus.GoalName(target.Goal);
            using (Fonts.PushCaption())
            {
                var goalSize = TextDraw.Measure(goal);
                TextDraw.At(goal, new Vector2(origin.X + avail - goalSize.X, midY - goalSize.Y * 0.5f), Styling.TextMuted);
            }
        }

        ImGui.Dummy(new Vector2(avail, lineHeight));
    }

    private static void DrawHeroCard(RunController controller, Vector4 accent, Vector4 accentSoft, string label)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var size = new Vector2(ImGui.GetContentRegionAvail().X, Layout.HeroCardHeight * scale);
        var origin = ImGui.GetCursorScreenPos();
        var end = origin + size;
        var dl = ImGui.GetWindowDrawList();
        var rounding = Styling.PanelRounding * scale;
        var fighting = controller.Phase == RunPhase.Fighting;

        Paint.Glass(dl, origin, end, rounding, accent, 0.10f, 0f, elevated: true);
        var border = Styling.PulseColor(Styling.WithAlpha(accent, 0.5f), accentSoft, fighting ? Styling.PulseFast : Styling.PulseMedium);
        Paint.Stroke(dl, origin, end, border, rounding, 1.6f);

        var padX = PadX * scale;
        var ringRadius = size.Y * 0.5f - 18f * scale;
        var ringCenter = new Vector2(origin.X + padX + ringRadius, origin.Y + size.Y * 0.5f);
        var thickness = 6f * scale;
        ProgressRing.Track(ringCenter, ringRadius, thickness, Styling.WithAlpha(Styling.BorderDim, 0.7f));
        ProgressRing.Sweep(ringCenter, ringRadius, thickness, accentSoft, Styling.PulseOrbit, MathF.PI * 0.6f, 1f);
        ProgressRing.CenterValue(ringCenter, controller.RunsCompleted.ToString(), Loc.T(L.Run.ClearedRing), Styling.TextStrong, accentSoft);

        var columnX = ringCenter.X + ringRadius + 20f * scale;
        var columnRight = end.X - padX;
        var columnWidth = columnRight - columnX;
        var y = origin.Y + 20f * scale;

        y += DrawPhaseChip(columnX, y, label, accent, accentSoft) + 10f * scale;

        using (Fonts.PushHeadline())
        {
            var text = TextDraw.Truncate(Headline(controller), columnWidth);
            TextDraw.At(text, new Vector2(columnX, y), Styling.TextStrong);
            y += TextDraw.Measure(text).Y + 10f * scale;
        }

        var barHeight = 10f * scale;
        Paint.IndeterminateBar(dl, new Vector2(columnX, y), columnWidth, barHeight, accent);
        y += barHeight + 8f * scale;

        using (Fonts.PushCaption())
        {
            TextDraw.At(TextDraw.Truncate(controller.Status, columnWidth * 0.6f), new Vector2(columnX, y), Styling.TextDim);
            if (controller.StopAfterDuty)
            {
                TextDraw.Right(Loc.T(L.Run.StoppingAfterDuty), columnRight, y, Styling.WithAlpha(Styling.AccentMintSoft, 0.9f));
            }
        }

        ImGui.Dummy(size);
    }

    private static string Headline(RunController controller)
    {
        if (controller.Duty is { } duty)
        {
            return duty.Name;
        }

        if (controller.Target is not { } target)
        {
            return Loc.T(L.Run.Working);
        }

        if (target.IsRoulette)
        {
            return Loc.T(L.Run.SourceRoulette);
        }

        return target.Duties.Count == 1 ? DutyCatalog.ById(target.Duties[0])?.Name ?? Loc.T(L.Run.Working) : Loc.T(L.Run.AnyOf, target.Duties.Count);
    }

    private static float DrawPhaseChip(float x, float y, string text, Vector4 accent, Vector4 accentSoft)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var dl = ImGui.GetWindowDrawList();
        var padX = 9f * scale;
        var padY = 3f * scale;

        using (Fonts.PushCaption())
        {
            var label = TextDraw.Upper(text);
            var textSize = TextDraw.Measure(label);
            var chipMin = new Vector2(x, y);
            var chipMax = chipMin + new Vector2(padX * 2f + textSize.X, textSize.Y + padY * 2f);

            Paint.Pill(dl, chipMin, chipMax, Styling.WithAlpha(accent, 0.28f), Styling.WithAlpha(accent, 0.65f));
            TextDraw.At(label, new Vector2(x + padX, y + padY), accentSoft);
            return chipMax.Y - chipMin.Y;
        }
    }

    private void DrawStatTiles(RunController controller)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 8f * scale;
        var tileWidth = (avail - gap * 3f) / 4f;
        var elapsed = controller.Elapsed;
        var perHour = elapsed.TotalHours > 0 ? controller.RunsCompleted / elapsed.TotalHours : 0;

        StatTile.Draw(Loc.T(L.Run.TileCleared), controller.RunsCompleted.ToString(), null, Styling.AccentBlue, tileWidth);
        ImGui.SameLine(0, gap);
        StatTile.Draw(Loc.T(L.Run.TilePerHour), controller.RunsCompleted > 0 ? perHour.ToString("F1", Loc.Culture) : "–", null, Styling.AccentMint, tileWidth);
        ImGui.SameLine(0, gap);
        StatTile.Draw(Loc.T(L.Goal.Tomestones), tomestoneTile, null, Styling.AccentAmber, tileWidth);
        ImGui.SameLine(0, gap);
        StatTile.Draw(Loc.T(L.Run.TileElapsed), Formatting.Elapsed(elapsed), null, Styling.AccentArc, tileWidth);
    }
}

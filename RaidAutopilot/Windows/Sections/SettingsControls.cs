using RaidAutopilot.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Numerics;

namespace RaidAutopilot.Windows.Sections;

internal static class SettingsControls
{
    public const float ToggleWidth = 40f;
    public const float RowSliderWidth = 180f;
    public const float RowComboWidth = 210f;
    public const float DutyComboWidth = 300f;
    public const float TextWidth = 300f;

    private const string SecondsFormat = "%d s";
    private const float RangeDragWidth = 62f;
    private const float RangeDashSlot = 14f;
    private const float RangeDragSpeed = 0.25f;

    public static float RangeInlineWidth()
        => RangeDragWidth * 2f + RangeDashSlot;

    public static void DrawToggle(Configuration cfg, Func<bool> getter, Action<bool> setter, string id)
    {
        var value = getter();
        if (ToggleSwitch.Draw(id, ref value))
        {
            setter(value);
            cfg.SaveSoon();
        }
    }

    public static void DrawIntSlider(Configuration cfg, string id, Func<int> getter, Action<int> setter,
        int minimum, int maximum, string format = SecondsFormat, float width = RowSliderWidth)
    {
        var value = getter();
        ImGui.SetNextItemWidth(width * ImGuiHelpers.GlobalScale);
        using (PushFrameColors())
        {
            if (ImGui.SliderInt(id, ref value, minimum, maximum, format))
            {
                setter(Math.Clamp(value, minimum, maximum));
                cfg.SaveSoon();
            }
        }
    }

    public static void DrawChoice(Configuration cfg, string id, string[] labels, Func<int> getter, Action<int> setter,
        float width = RowComboWidth, bool searchable = false)
    {
        var selected = getter();
        if (Dropdown.Draw(id, labels, ref selected, width, searchable: searchable))
        {
            setter(selected);
            cfg.SaveSoon();
        }
    }

    public static void DrawText(Configuration cfg, string id, string hint, Func<string> getter, Action<string> setter, int maxLength,
        float width = TextWidth)
    {
        var value = getter();
        ImGui.SetNextItemWidth(width * ImGuiHelpers.GlobalScale);
        using (PushFrameColors())
        {
            if (ImGui.InputTextWithHint(id, hint, ref value, maxLength))
            {
                setter(value);
                cfg.SaveSoon();
            }
        }
    }

    // A row whose control is a piece of text, right-aligned like the switches and sliders.
    public static void DrawValue(string label, string? help, string value, Vector4 color)
    {
        var scale = ImGuiHelpers.GlobalScale;
        SettingsRow.Draw(label, help, ImGui.CalcTextSize(value).X / scale, () =>
        {
            using (ImRaii.PushColor(ImGuiCol.Text, color))
            {
                ImGui.TextUnformatted(value);
            }
        }, ImGui.GetTextLineHeight() / scale);
    }

    public static void DrawRangeInline(Configuration cfg, string minId, string maxId,
        Func<int> getMin, Action<int> setMin, Func<int> getMax, Action<int> setMax, int maxValue)
    {
        using var colors = PushFrameColors();

        DrawRangeBound(cfg, minId, getMin, setMin, maxValue,
            onChanged: value => { if (value > getMax()) setMax(value); });

        DrawRangeDash();

        DrawRangeBound(cfg, maxId, getMax, setMax, maxValue,
            onChanged: value => { if (value < getMin()) setMin(value); });
    }

    private static void DrawRangeBound(Configuration cfg, string id, Func<int> getter, Action<int> setter,
        int maxValue, Action<int> onChanged)
    {
        var value = getter();
        ImGui.SetNextItemWidth(RangeDragWidth * ImGuiHelpers.GlobalScale);
        if (!ImGui.DragInt(id, ref value, RangeDragSpeed, 0, maxValue, SecondsFormat))
        {
            return;
        }

        value = Math.Clamp(value, 0, maxValue);
        setter(value);
        onChanged(value);
        cfg.SaveSoon();
    }

    private static void DrawRangeDash()
    {
        var dashSlot = RangeDashSlot * ImGuiHelpers.GlobalScale;

        ImGui.SameLine(0f, 0f);
        var slotOrigin = ImGui.GetCursorScreenPos();
        var dashSize = ImGui.CalcTextSize("-");
        ImGui.SetCursorScreenPos(slotOrigin + new Vector2((dashSlot - dashSize.X) * 0.5f, (ImGui.GetFrameHeight() - dashSize.Y) * 0.5f));
        using (ImRaii.PushColor(ImGuiCol.Text, Styling.TextMuted))
        {
            ImGui.TextUnformatted("-");
        }

        ImGui.SameLine(0f, 0f);
        ImGui.SetCursorScreenPos(slotOrigin with { X = slotOrigin.X + dashSlot });
    }

    public static IDisposable PushFrameColors()
        => ImRaii.PushColor(ImGuiCol.SliderGrab, Styling.AccentArc)
            .Push(ImGuiCol.SliderGrabActive, Styling.AccentArcSoft)
            .Push(ImGuiCol.FrameBg, Styling.SliderBg)
            .Push(ImGuiCol.FrameBgHovered, Styling.CardBgHover)
            .Push(ImGuiCol.FrameBgActive, Styling.CardBgHover);
}

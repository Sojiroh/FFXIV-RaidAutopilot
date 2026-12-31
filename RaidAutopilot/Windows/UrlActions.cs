using RaidAutopilot.Core;
using RaidAutopilot.Windows.Components;
using Dalamud.Bindings.ImGui;
using System.Diagnostics;

namespace RaidAutopilot.Windows;

internal static class UrlActions
{
    public static void OpenInBrowser(string url, Action<Exception>? onError = null)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception exception)
        {
            ImGui.SetClipboardText(url);
            onError?.Invoke(exception);
        }
    }

    public static void OpenOrCopy(string url)
        => OpenInBrowser(url, exception =>
            RunLog.Error(exception, $"Could not open {url} in a browser; copied it to the clipboard instead"));

    public static void HoveredLinkInteraction(string url, string tooltip)
    {
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        Tooltip.Show(tooltip);
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            OpenOrCopy(url);
        }
        else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
        {
            ImGui.SetClipboardText(url);
        }
    }
}

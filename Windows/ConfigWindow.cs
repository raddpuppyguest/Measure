using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface.Windowing;

namespace Measure.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly Configuration configuration;
    private bool listeningForHotkey;

    public ConfigWindow(Plugin plugin) : base("Measure Settings###MeasureConfig")
    {
        Flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse;
        configuration = plugin.Configuration;
    }

    public void Dispose() { }

    public override void Draw()
    {
        ImGui.TextUnformatted("Hotkey:");
        ImGui.SameLine();

        var label = listeningForHotkey ? "Press any key... (Esc to cancel)###HotkeyButton" : $"{configuration.Hotkey}###HotkeyButton";
        if (ImGui.Button(label))
            listeningForHotkey = true;

        if (listeningForHotkey)
            CaptureHotkey();

        var duration = configuration.OverlayDurationSeconds;
        if (ImGui.SliderFloat("Overlay duration (seconds)", ref duration, 1f, 15f, "%.1f"))
        {
            configuration.OverlayDurationSeconds = duration;
            configuration.Save();
        }

        var color = configuration.OverlayColor;
        if (ImGui.ColorEdit4("Overlay color", ref color))
        {
            configuration.OverlayColor = color;
            configuration.Save();
        }

        var fontSize = configuration.OverlayFontSize;
        if (ImGui.SliderFloat("Overlay text size", ref fontSize, 8f, 48f, "%.0f"))
        {
            configuration.OverlayFontSize = fontSize;
            configuration.Save();
        }

        var echoToChat = configuration.EchoToChat;
        if (ImGui.Checkbox("Echo results to chat log", ref echoToChat))
        {
            configuration.EchoToChat = echoToChat;
            configuration.Save();
        }

        ImGui.Separator();
        ImGui.TextWrapped("Press the hotkey, then click two points in the world to measure the horizontal ground distance between them in yalms.");
    }

    private void CaptureHotkey()
    {
        if (ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            listeningForHotkey = false;
            return;
        }

        foreach (var key in Plugin.KeyState.GetValidVirtualKeys())
        {
            if (key == VirtualKey.ESCAPE)
                continue;

            if (!Plugin.KeyState[key])
                continue;

            configuration.Hotkey = key;
            configuration.Save();
            listeningForHotkey = false;
            break;
        }
    }
}

using System;
using System.Numerics;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Keys;

namespace Measure;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    public VirtualKey Hotkey { get; set; } = VirtualKey.F9;

    public float OverlayDurationSeconds { get; set; } = 5f;

    public Vector4 OverlayColor { get; set; } = new(1f, 1f, 0.2f, 1f);

    public float OverlayFontSize { get; set; } = 16f;

    public bool EchoToChat { get; set; } = true;

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}

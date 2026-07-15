using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Measure.Windows;

namespace Measure;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IKeyState KeyState { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private const string CommandName = "/measure";

    public Configuration Configuration { get; init; }

    public readonly WindowSystem WindowSystem = new("Measure");
    private ConfigWindow ConfigWindow { get; init; }
    private MeasureController Controller { get; init; }

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        Controller = new MeasureController(Configuration, GameGui, ChatGui, KeyState, Log);

        ConfigWindow = new ConfigWindow(this);
        WindowSystem.AddWindow(ConfigWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open Measure settings. Use '/measure arm' to start a measurement without the hotkey."
        });

        PluginInterface.UiBuilder.Draw += DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        Framework.Update += Controller.OnFrameworkUpdate;
    }

    public void Dispose()
    {
        Framework.Update -= Controller.OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        WindowSystem.RemoveAllWindows();
        ConfigWindow.Dispose();
        CommandManager.RemoveHandler(CommandName);
    }

    private void DrawUi()
    {
        WindowSystem.Draw();
        Controller.Draw();
    }

    private void ToggleConfigUi() => ConfigWindow.Toggle();

    private void OnCommand(string command, string args)
    {
        if (args.Trim().Equals("arm", System.StringComparison.OrdinalIgnoreCase))
            Controller.Arm();
        else
            ConfigWindow.Toggle();
    }
}

using System.Runtime.CompilerServices;
using Barotrauma;
using Barotrauma.Plugins;
using HarmonyLib;
using Microsoft.Xna.Framework;

[assembly: IgnoresAccessChecksTo("BarotraumaCore")]
[assembly: IgnoresAccessChecksTo("Barotrauma")]
[assembly: IgnoresAccessChecksTo("DedicatedServer")]
namespace FlexibleAppearanceMenu;
public partial class FlexibleAppearanceMenu : IBarotraumaPlugin
{
    private static IDebugConsole? _debugConsole;
    private static IHarmonyProvider? _harmonyProvider;

    internal static IDebugConsole DebugConsole => _debugConsole ??= PluginServiceProvider.GetService<IDebugConsole>();
    internal static IHarmonyProvider HarmonyProvider => _harmonyProvider ??= PluginServiceProvider.GetService<IHarmonyProvider>();
    internal static Harmony Harmony => HarmonyProvider.GetHarmony();

    public void Init()
    {
        DebugConsole.NewMessage("Plugin loaded", Color.Lime);

        AppearanceMenuHook.Init(this);
    }

    public void OnContentLoaded() {}

    public void Dispose() 
    { 
        AppearanceMenuHook.Dispose();

        DebugConsole.NewMessage("Plugin unloaded", Color.Red);
    }

    internal void BuildAppearanceMenu(CharacterInfo.AppearanceCustomizationMenu instance)
    {
        
    }
}
using System.Runtime.CompilerServices;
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

    private partial void InitProjectSpecific();
    private partial void DisposeProjectSpecific();

    public void Init()
    {
        DebugConsole.NewMessage("Plugin loaded", Color.Lime);

        InitProjectSpecific();
    }

    public void OnContentLoaded()
    {
        
    }

    public void Dispose() 
    { 
        DebugConsole.NewMessage("Plugin unloaded", Color.Red);

        DisposeProjectSpecific(); 
    }
}
using System.Runtime.CompilerServices;
using Barotrauma;
using Barotrauma.Plugins;
using AppearanceCustomizationMenu = Barotrauma.CharacterInfo.AppearanceCustomizationMenu;
using HarmonyLib;
using Microsoft.Xna.Framework;
using HarmonyLib.Tools;


[assembly: IgnoresAccessChecksTo("BarotraumaCore")]
[assembly: IgnoresAccessChecksTo("Barotrauma")]
[assembly: IgnoresAccessChecksTo("DedicatedServer")]
namespace FlexibleAppearanceMenu;
public partial class FlexibleAppearanceMenu : IBarotraumaPlugin
{
    private static FlexibleAppearanceMenu _this = null!;
    public static FlexibleAppearanceMenu? Instance => _this;

    private static IDebugConsole? _debugConsole;
    private static IHarmonyProvider? _harmonyProvider;
    private static IContentPackageRetrievalService? _contentPackageRetrievalService;

    public static IDebugConsole DebugConsole => _debugConsole ??= PluginServiceProvider.GetService<IDebugConsole>();
    internal static IContentPackageRetrievalService ContentPackageRetrievalService => _contentPackageRetrievalService ??= PluginServiceProvider.GetService<IContentPackageRetrievalService>();
    internal static IHarmonyProvider HarmonyProvider => _harmonyProvider ??= PluginServiceProvider.GetService<IHarmonyProvider>();
    internal static Harmony Harmony => HarmonyProvider.GetHarmony();

    public void Init()
    {
        _this = this;

        Harmony.Patch(
            original: AccessTools.Method(typeof(AppearanceCustomizationMenu), nameof(AppearanceCustomizationMenu.RecreateFrameContents)),
            prefix: new HarmonyMethod(typeof(FlexibleAppearanceMenu), nameof(FlexibleAppearanceMenu.__appearanceMenuHook))
        );

        MountDependencies();

        DebugConsole.NewMessage("Plugin loaded", Color.Lime);
    }

    public void OnContentLoaded() {}

    public void Dispose() 
    {
        UnmountDependencies();
        _this = null!;
        DebugConsole.NewMessage("Plugin unloaded", Color.Red);
    }
    
    private static bool __appearanceMenuHook(AppearanceCustomizationMenu __instance)
    {
        _this.BuildAppearanceMenu(__instance);
        return false;
    }
}
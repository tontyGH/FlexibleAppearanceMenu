using System.Data;
using Barotrauma;
using Barotrauma.Plugins;
using HarmonyLib;

namespace FlexibleAppearanceMenu;

[HarmonyPatch(typeof(CharacterInfo.AppearanceCustomizationMenu), nameof(CharacterInfo.AppearanceCustomizationMenu.RecreateFrameContents))]
internal static class AppearanceMenuHook
{
    private static FlexibleAppearanceMenu _plugin = null!;

    internal static void Init(FlexibleAppearanceMenu plugin)
    {
        _plugin = plugin;   
    }

    internal static void Dispose()
    {
        _plugin = null!;
    }

    private static bool Prefix(CharacterInfo.AppearanceCustomizationMenu __instance)
    {
        _plugin.BuildAppearanceMenu(__instance);
        return false; 
    }
}
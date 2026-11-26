using Barotrauma;
using Barotrauma.Plugins;
using HarmonyLib;
using AppearanceCustomizationMenu = Barotrauma.CharacterInfo.AppearanceCustomizationMenu;

namespace FlexibleAppearanceMenu;

public partial class FlexibleAppearanceMenu
{
    private partial void InitProjectSpecific()
    {
        AppearanceMenuHook.Init(this);
    }

    private partial void DisposeProjectSpecific()
    {
        AppearanceMenuHook.Dispose();        
    }

    internal void BuildAppearanceMenu(AppearanceCustomizationMenu instance)
    {
        DebugConsole.NewMessage("hello");
    }
}
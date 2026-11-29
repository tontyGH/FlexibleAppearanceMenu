using System.Collections.Immutable;
using Barotrauma;
using FlexibleAppearanceMenu.Settings;

namespace FlexibleAppearanceMenu;

public static class MenuSettings {
    internal static readonly Dictionary<Identifier, CustomSetting> _customSettings = [];
    public static ImmutableDictionary<Identifier, CustomSetting> CustomSettings => _customSettings.ToImmutableDictionary();

    internal static void Dispose() {
        _customSettings.Clear();
    }

    public static void RemoveSetting(params Identifier[] settings) {
        foreach(var setting in settings) {
           _customSettings.Remove(setting); 
        }
    }

    private static bool CanAddSetting(Identifier settingLabel) {
        if(settingLabel.IsEmpty) {
            DebugConsole.ThrowError($"Tried to add empty label as a setting");
            return false;
        }

        if(_customSettings.ContainsKey(settingLabel)) {
            DebugConsole.ThrowError($"Setting \"{settingLabel}\" is already reserved! Is there a mod conflict?");
            return false;
        }

        return true;
    }

    public static bool AddListSetting<T>(
        Identifier settingLabel, 
        IReadOnlyCollection<T> options, 
        Func<T, Sprite> getSprite, 
        CustomSetting.IsSelectedHandler<T> isSelected, 
        CustomSetting.OnSelectedHandler<T> onSelected
    ) {
        if(!CanAddSetting(settingLabel)) {
            return false;
        }

        _customSettings.Add(settingLabel, new CustomListSetting<T>(options, getSprite, isSelected, onSelected));
        return true;
    }
}
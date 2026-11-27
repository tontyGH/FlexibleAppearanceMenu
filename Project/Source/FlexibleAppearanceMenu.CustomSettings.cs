
using System.Collections.Immutable;
using Barotrauma;
using FlexibleAppearanceMenu.MenuSettings;

namespace FlexibleAppearanceMenu;
public partial class FlexibleAppearanceMenu {
    private readonly Dictionary<Identifier, CustomSetting> _customSettings = [];

    public ImmutableDictionary<Identifier, CustomSetting> CustomSettings => _customSettings.ToImmutableDictionary();

    private bool CanAddSetting(Identifier settingLabel) {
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

    private bool CanAddSetting<T>(Identifier settingLabel, List<T> options) {
        if(!CanAddSetting(settingLabel)) {
            return false;
        }

        if(options.Count == 0) {
            DebugConsole.ThrowError($"{settingLabel} setting forgot to supply options!");
            return false;
        }

        return true;
    }

    public bool AddListSetting<T>(Identifier settingLabel, List<T> options, Func<T, Sprite> getSprite, Func<T, bool> isSelected, Func<T, bool> onSelected) {
        if(!CanAddSetting(settingLabel, options)) {
            return false;
        }

        _customSettings.Add(settingLabel, new CustomListSetting<T>(options, getSprite, isSelected, onSelected));
        return true;
    }
}
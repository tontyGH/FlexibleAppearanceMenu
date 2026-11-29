using System.Collections.Immutable;
using Barotrauma;
using Barotrauma.Extensions;
using FlexibleAppearanceMenu.Settings;

namespace FlexibleAppearanceMenu;

public static class MenuSettings {
    internal static SettingsBundle BaseSettings;
    internal static readonly Dictionary<Identifier, SettingsBundle> _settingsBundles = [];

    private static bool _settingsDirty = false;
    private static readonly List<CustomSetting> _allSettings = [];
    public static IReadOnlyList<CustomSetting> AllSettings { get {
        if(_settingsDirty) {
            _allSettings.Sort((a, b) => {
                if(a.Order.CompareTo(b.Order) is not 0 and { } orderComp) {
                    return orderComp;
                }
                
                if(a.Identifier.CompareTo(b.Identifier) is not 0 and { } identifierComp ) {
                    return identifierComp;
                }

                return a.Bundle.Identifier.CompareTo(b.Bundle.Identifier);
            });
            _settingsDirty = false;
        }

        return _allSettings;
    }}

    static MenuSettings() {
        BaseSettings = AddBundle("BarotraumaBaseSettings".ToIdentifier());
    }

    internal static void Dispose() {
        _settingsBundles.ForEach((bundle) => bundle.Value.Dispose());
        _settingsBundles.Clear();
    }

    public static SettingsBundle AddBundle(string identifier) => AddBundle(identifier.ToIdentifier());
    public static SettingsBundle AddBundle(Identifier identifier) {
        if(_settingsBundles.TryGetValue(identifier, out var bundle)) {
            if(bundle == BaseSettings) {
                throw new AccessViolationException("Accessing the built-in settings is forbidden, does what you're doing really need this?");
            }
            DebugConsole.ThrowError($"Tried to register a setting twice: {identifier.ToString().ToLowerInvariant()}");
        }
        else {
            bundle = new(identifier);
            bundle.OnDisposed += OnBundleDropped;
            bundle.OnCleared += OnBundleCleared;
            bundle.OnSettingAdded += OnSettingAdded;
            _settingsBundles.Add(identifier, bundle);
            DebugConsole.NewMessage($"New bundle {identifier}");
        }

        return bundle;
    }

    private static void OnSettingAdded(CustomSetting setting) {
        DebugConsole.NewMessage($"Add setting {setting.Identifier}");
       _allSettings.Add(setting);
       _settingsDirty = true; 
    }

    private static void OnBundleCleared(SettingsBundle bundle) {
        DebugConsole.NewMessage($"Clear bundle {bundle.Identifier}");
        _allSettings.RemoveAll(setting => setting.Bundle == bundle);
        _settingsDirty = true;
    }

    private static void OnBundleDropped(SettingsBundle bundle) {
        DebugConsole.NewMessage($"Drop bundle {bundle.Identifier}");
        _settingsBundles.Remove(bundle.Identifier);
    }
}
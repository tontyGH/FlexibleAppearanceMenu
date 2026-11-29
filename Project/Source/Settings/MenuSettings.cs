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
        var tagSetting = BaseSettings.AddLabelSetting<Identifier>(
            "Tags".ToIdentifier(),
            100,
            (info, _) => [.. info.Prefab.VarTags[info.Prefab.MenuCategoryVar].OrderBy(t => t.Value).Reverse()],
            (v) => v,
            (value, info, _, _) => {
                return info.Head.Preset.TagSet.Contains(value);
            },
            (value, info, instance, button) => {
                instance.HeadSelectionList ??= UIBuilder.HeadSelectionList(instance.parentComponent, (GUIButton)button, info.HeadSprite);
                return FlexibleAppearanceMenu.OpenHeadSelection((GUIButton)button, value, instance.HeadSelectionList, info, (newInfo) => {
                    if(!info.Head.Preset.Equals(newInfo)) {
                        var infoHead = info.Head;
                        var oldSkinColor = infoHead.SkinColor;
                        var oldHairColor = infoHead.HairColor;
                        var oldFacialHairColor = infoHead.FacialHairColor;

                        info.Head = new CharacterInfo.HeadInfo(info, newInfo, infoHead.HairIndex, infoHead.MoustacheIndex, infoHead.FaceAttachmentIndex);
                        infoHead = info.Head;

                        infoHead.SkinColor = oldSkinColor;
                        infoHead.HairColor = oldHairColor;
                        infoHead.FacialHairColor = oldFacialHairColor;
                    }

                    instance.RecreateFrameContents();
                    instance.OnHeadSwitch(instance);
                    if(instance.HeadSelectionList is not null) {
                        instance.HeadSelectionList.Visible = false;
                    }
                });
            }
        )!;
        tagSetting.GetCategoryLabel = (info, _) => info.Prefab.MenuCategoryVar;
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
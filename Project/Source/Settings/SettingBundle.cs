
using Barotrauma;
using Barotrauma.Extensions;

namespace FlexibleAppearanceMenu.Settings;
public class SettingsBundle : IDisposable {
    private readonly Dictionary<Identifier, CustomSetting> _settings = [];
    public IReadOnlyDictionary<Identifier, CustomSetting> CustomSettings => _settings;

    public readonly Identifier Identifier;

    internal event Action<CustomSetting>? OnSettingAdded;
    internal event Action<SettingsBundle>? OnDisposed;
    internal event Action<SettingsBundle>? OnCleared;

    internal SettingsBundle(Identifier identifier) {
        Identifier = identifier.ToString().ToUpperInvariant().ToIdentifier();
    }

    public void Dispose() {
        GC.SuppressFinalize(this);
        ClearSettings();
        OnDisposed?.Invoke(this);
    }

    private void AddSetting(Identifier identifier, CustomSetting setting) {
        _settings.Add(identifier, setting);
        OnSettingAdded?.Invoke(setting);
    }

    private bool CanAddSetting(Identifier settingLabel) {
        if(settingLabel.IsEmpty) {
            DebugConsole.ThrowError($"Bundle {Identifier} tried to add empty label as a setting");
            return false;
        }

        if(_settings.ContainsKey(settingLabel)) {
            DebugConsole.ThrowError($"Bundle {Identifier} tried to reserve setting \"{$"{settingLabel}".ToLowerInvariant()}\" twice");
            return false;
        }

        return true;
    }

    public void ClearSettings() {
        _settings.Values.ForEach((setting) => setting.Dispose());
        _settings.Clear();
        OnCleared?.Invoke(this);
    }

    public bool AddListSetting<T>(
        Identifier settingLabel,
        double order, 
        IReadOnlyCollection<T> options, 
        Func<T, Sprite> getSprite, 
        CustomSetting.IsSelectedHandler<T> isSelected, 
        CustomSetting.OnSelectedHandler<T> onSelected
    ) {
        if(!CanAddSetting(settingLabel)) {
            return false;
        }

        AddSetting(settingLabel, new ListSetting<T>(this, settingLabel, order, options, getSprite, isSelected, onSelected));
        return true;
    }
}
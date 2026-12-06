using Microsoft.Xna.Framework;
using AppearanceCustomizationMenu = Barotrauma.CharacterInfo.AppearanceCustomizationMenu;
using Barotrauma;

namespace FlexibleAppearanceMenu.Settings;

public abstract class CustomSetting : IDisposable {
    public readonly SettingsBundle Bundle;
    public readonly Identifier Identifier;
    public readonly double Order;

    public Func<CharacterInfo, AppearanceCustomizationMenu,  Identifier> GetCategoryLabel;

    private List<Action> _toUnsubscribe = [];

    public delegate IReadOnlyCollection<T> GetValuesHandler<T>(CharacterInfo characterInfo, AppearanceCustomizationMenu instance);
    public delegate bool IsSelectedHandler<T>(T userdata, CharacterInfo characterInfo, AppearanceCustomizationMenu instance, GUIComponent parent);
    public delegate bool OnSelectedHandler<T>(T userdata, CharacterInfo characterInfo, AppearanceCustomizationMenu instance, GUIComponent parent);

    public CustomSetting(SettingsBundle bundle, Identifier identifier, double order) {
        Bundle = bundle;
        Identifier = identifier;
        Order = order;

        GetCategoryLabel = (_,_) => Identifier;
    }

    public abstract GUIComponent? Build(GUIComponent parent, CharacterInfo info, AppearanceCustomizationMenu instance, Action refreshEvent);

    /// <remarks>
    /// This exists because events are counted as hard references for the arguments, 
    /// which can be devastating if the arguments are reference counted (like prefabs)
    /// This is the cleanest solution that I could figure out.
    /// </remarks>
    protected void QueueUnsubscribe<T>(T obj, Action<T> handler) {
        var weakRef = new WeakReference(obj);
        _toUnsubscribe.Add(() => {
            if(weakRef.Target is not null and T truke) {
                handler(truke);
            }
        });
    }

    public virtual void Dispose() {
       GC.SuppressFinalize(this); 
       foreach(var unsubscription in _toUnsubscribe) {
            unsubscription();
        }
    }
}

public sealed class ListSetting<T> : CustomSetting {
    internal IReadOnlyCollection<T> Values;
    internal Func<T, Sprite> GetSprite;
    internal IsSelectedHandler<T> IsSelected;
    internal OnSelectedHandler<T> OnSelected;

    public ListSetting(
        SettingsBundle bundle,
        Identifier identifier,
        double order,

        IReadOnlyCollection<T> values, 
        Func<T, Sprite> getSprite, 
        IsSelectedHandler<T> isSelected, 
        OnSelectedHandler<T> onSelected
    ) : base(bundle, identifier, order) 
    {
        Values = values;
        GetSprite = getSprite;
        IsSelected = isSelected;
        OnSelected = onSelected;
    }

    public override void Dispose() {
        Values = null!;
        GetSprite = null!;
        IsSelected = null!;
        OnSelected = null!;

        base.Dispose();
    }

    public override GUIComponent? Build(GUIComponent parent, CharacterInfo info, AppearanceCustomizationMenu instance, Action refreshEvent) {
        if(Values.Count == 0) {
            return null;
        }

        var listCategory = UIBuilder.ListCategory(GetCategoryLabel(info, instance), parent);
        foreach(T value in Values) {
            var button = UIBuilder.ListCategoryButton(new WeakReference(value), listCategory);
            var sprite = GetSprite(value); 
            var image = new GUIImage(new(Vector2.One, button.RectTransform), sprite, true);

            button.Selected = IsSelected(value, info, instance, button);

            GUIButton.OnClickedHandler handler;
            button.OnClicked += handler = (_, _) => {
                if(OnSelected(value, info, instance, button)) {
                    refreshEvent();
                }
                return false;
            };
            QueueUnsubscribe(button, (btn) => btn.OnClicked -= handler);
        }

        return listCategory;
    }
}

public sealed class LabelSetting<T> : CustomSetting {
    internal GetValuesHandler<T> GetValues;
    internal Func<T, Identifier> GetLabel;
    internal IsSelectedHandler<T> IsSelected;
    internal OnSelectedHandler<T> OnSelected;

    public LabelSetting(
        SettingsBundle bundle, 
        Identifier identifier, 
        double order,

        GetValuesHandler<T> getValues,
        Func<T, Identifier> getLabel,
        IsSelectedHandler<T> isSelected,
        OnSelectedHandler<T> onSelected
    ) : base(bundle, identifier, order) 
    {
        GetValues = getValues;
        GetLabel = getLabel;
        IsSelected = isSelected;
        OnSelected = onSelected;
    }

    public override void Dispose()
    {
        GetValues = null!;
        GetLabel = null!;
        IsSelected = null!;
        OnSelected = null!;

        base.Dispose();
    }

    public override GUIComponent? Build(GUIComponent parent, CharacterInfo info, AppearanceCustomizationMenu instance, Action refreshEvent) {
        GUIComponent menuCategory = UIBuilder.MenuCategory(GetCategoryLabel(info, instance), parent);

        foreach(T value in GetValues(info, instance)) {
            GUIButton button = UIBuilder.MenuCategoryButton(GetLabel(value), menuCategory);
            button.Selected = IsSelected(value, info, instance, button);

            GUIButton.OnClickedHandler handler; 
            button.OnClicked += handler = (_,_) => {
                if(OnSelected(value, info, instance, button)) {
                    refreshEvent();
                }
                return false;
            };
            QueueUnsubscribe(button, (btn) => btn.OnClicked -= handler);
        }

        return menuCategory;
    }
}
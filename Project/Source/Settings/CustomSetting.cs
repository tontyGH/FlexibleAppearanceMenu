using Microsoft.Xna.Framework;
using AppearanceCustomizationMenu = Barotrauma.CharacterInfo.AppearanceCustomizationMenu;
using Barotrauma;

namespace FlexibleAppearanceMenu.Settings;

public abstract class CustomSetting : IDisposable {
    public readonly SettingsBundle Bundle;
    public readonly Identifier Identifier;
    public readonly double Order;

    public delegate bool IsSelectedHandler<T>(T userdata, CharacterInfo characterInfo, AppearanceCustomizationMenu instance);
    public delegate bool OnSelectedHandler<T>(T userdata, CharacterInfo characterInfo, AppearanceCustomizationMenu instance);

    public CustomSetting(SettingsBundle bundle, Identifier identifier, double order) {
        Bundle = bundle;
        Identifier = identifier;
        Order = order;
    }

    public abstract GUIComponent? Build(GUIComponent parent, CharacterInfo info, AppearanceCustomizationMenu instance, Action refreshEvent);

    public virtual void Dispose() {
       GC.SuppressFinalize(this); 
    }
}

public sealed class ListSetting<T> : CustomSetting {
    internal IReadOnlyCollection<T> Values;
    internal Func<T, Sprite> GetSprite;
    internal IsSelectedHandler<T> IsSelected;
    internal OnSelectedHandler<T> OnSelected;

    public ListSetting(
        SettingsBundle parent,
        Identifier identifier,
        double order,

        IReadOnlyCollection<T> values, 
        Func<T, Sprite> getSprite, 
        IsSelectedHandler<T> isSelected, 
        OnSelectedHandler<T> onSelected
    ) : base(parent, identifier, order) 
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

        var listCategory = UIBuilder.ListCategory(Identifier, parent);
        foreach(T value in Values) {
            var button = UIBuilder.ListCategoryButton(value, listCategory);
            var sprite = GetSprite(value); 
            var image = new GUIImage(new(Vector2.One, button.RectTransform), sprite, true);

            button.Selected = IsSelected(value, info, instance);
            button.OnClicked += (_,_) => {
                if(OnSelected(value, info, instance)) {
                    refreshEvent();
                }
                return false;
            };
        }
        return listCategory;
    }
}
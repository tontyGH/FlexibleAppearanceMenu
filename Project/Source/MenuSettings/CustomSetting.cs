using Microsoft.Xna.Framework;
using Barotrauma;

namespace FlexibleAppearanceMenu.MenuSettings;

public abstract class CustomSetting : IDisposable {
    public abstract GUIComponent? Build(Identifier identifier, GUIComponent parent, Action refreshEvent);

    public virtual void Dispose() {
       GC.SuppressFinalize(this); 
    }
}

public class CustomListSetting<T> : CustomSetting {
    internal List<T> Values;
    internal Func<T, Sprite> GetSprite;
    internal Func<T, bool> IsSelected;
    internal Func<T, bool> OnSelected;

    public CustomListSetting(List<T> values, Func<T, Sprite> getSprite, Func<T, bool> isSelected, Func<T, bool> onSelected) {
        Values = values;
        GetSprite = getSprite;
        IsSelected = isSelected;
        OnSelected = onSelected;
    }

    public override void Dispose() {
        Values = null!;
        IsSelected = null!;
        OnSelected = null!;

        base.Dispose();
    }

    public override GUIComponent? Build(Identifier identifier, GUIComponent parent, Action refreshEvent) {
        if(Values.Count == 0) {
            return null;
        }

        var listCategory = UIBuilder.ListCategory(identifier, parent);
        foreach(T value in Values) {
           var button = UIBuilder.ListCategoryButton(value, listCategory);
           var sprite = GetSprite(value); 
           var image = new GUIImage(new(Vector2.One, button.RectTransform), sprite, true);

           button.Selected = IsSelected(value);
           button.OnClicked += (_,_) => {
                if(OnSelected(value)) {
                    refreshEvent();
                }
                return false;
            };
        }
        return listCategory;
    }
}
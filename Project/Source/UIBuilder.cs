using Barotrauma;
using Microsoft.Xna.Framework;

internal static class UIBuilder
{
    private static LocalizedString GetTag(Identifier tag)
    {
        if(TextManager.Get(tag) is { Length: not 0 } translatedTag) {
            return translatedTag;
        }
        return tag.ToString(); 
    }

    private static RectTransform _buildCategoryBaseRT(Identifier labelTag, GUIComponent parent, float width = 0.6f, float height = 0.166f)
    {
        GUILayoutGroup layoutGroup = new(new(new Vector2(1f, height), parent.RectTransform));

        var newLabelTag = GetTag(labelTag);
        GUITextBlock label = new(
            new(new Vector2(1f, 0.5f), layoutGroup.RectTransform),
            newLabelTag,
            font: GUIStyle.SubHeadingFont
        );

        GUIFrame bottomItem = new(new( new Vector2(1f, 0.5f), layoutGroup.RectTransform), style: null);

        return new(new Vector2(width, 1f), bottomItem.RectTransform, Anchor.Center);
    }

    public static GUIButton MenuCategoryButton(Identifier tag, GUIComponent parent) => 
        new(new(Vector2.One, parent.RectTransform), GetTag(tag), style: "ListBoxElement") 
        {
            UserData = tag
        };

    public static GUILayoutGroup MenuCategory(Identifier labelTag, GUIComponent parent) => 
        new(_buildCategoryBaseRT(labelTag, parent, width: 1), true)
        {
            Stretch = true, 
            RelativeSpacing = 0.05f
        };

    public static GUIScrollBar SliderCategory(Identifier labelTag, GUIComponent parent, int initial, int count) =>
        new(_buildCategoryBaseRT(labelTag, parent), style: "GUISlider") 
        {
            Range = new Vector2(0, count),
            StepValue = 1,
            BarScrollValue = initial,
            BarSize = 1f / (count + 1)
        };

    public static GUIDropDown ColorCategory(Identifier labelTag, GUIComponent parent, List<Color> options, Func<Color> getter, Action<Color> setter)
    {
        if(options.Count <= 1)
        {
            return null!;
        }
        GUIDropDown dropdown = new(_buildCategoryBaseRT(labelTag, parent, width: 0.4f))
            {AllowNonText = true};

        var listBox = dropdown.ListBox;
        listBox.UseGridLayout = true;
        {
            var listBoxSize = listBox.RectTransform.RelativeSize;
            listBox.RectTransform.RelativeSize = new(listBoxSize.X * 1.75f, listBoxSize.Y);
        }

        {   // dropdown button display
            GUIButton dropdownButton = dropdown.GetChild<GUIButton>();
            RectTransform buttonFrameRT = new(Vector2.One * 0.7f, dropdownButton.RectTransform, Anchor.CenterLeft)
                {RelativeOffset = new(0.05f, 0f)};
            GUIFrame buttonFrame = new(buttonFrameRT, style: null)
                {Color = getter(), HoverColor = getter()};

            dropdown.OnSelected += (selected, color) => {
                setter((Color)color);
                buttonFrame.Color = getter();
                buttonFrame.HoverColor = getter();
                return true;
            };
        }

        foreach(Color option in options)
        {
            GUIFrame optionElement = new(
                new(new Vector2(0.25f, 1f/3f), listBox.Content.RectTransform),
                "ListBoxElement"
            )   {UserData = option, CanBeFocused = true};

            GUIFrame colorElement = new(new(Vector2.One * 0.75f, optionElement.RectTransform, Anchor.Center), style: null) 
                {Color = option, HoverColor = option, OutlineColor = Color.Lerp(Color.Black, option, 0.5f)};
        }

        dropdown.Select(listBox.Content.GetChildIndex(listBox.Content.FindChild(getter(), false)));
        return dropdown;
    }

    public static GUIFrame ListCategory(Identifier labelTag, GUIComponent parent) {
        var listCategoryRT = _buildCategoryBaseRT(labelTag, parent, width: 1f, height: 0.3f);
        var labelProbably = listCategoryRT.Parent.Parent.GetChild(0);
        labelProbably.Resize(new Vector2(1f, 0.25f));
        listCategoryRT.Parent.Resize(new Vector2(1f, 0.75f));

        var listCategoryContainer = new GUIListBox(listCategoryRT, true)
            {AutoHideScrollBar = false, ScrollBarVisible = true};

        return listCategoryContainer.Content;
    }

    public static GUIButton ListCategoryButton<T>(T data, GUIComponent parent) => 
        new GUIButton(new(new Vector2(1.13f, 1f), parent.rectTransform, scaleBasis: ScaleBasis.BothHeight), style: "ListBoxElementSquare") 
        {
            UserData = data,
        };

    public static GUIListBox HeadSelectionList(GUIComponent parent, GUIButton button, Sprite basis) {
        var ratio = basis.RelativeSize.Y / basis.RelativeSize.X;
        var rect = new RectTransform(new Point(parent.Rect.Width, (int)(parent.Rect.Width * ratio * 0.6)), GUI.Canvas)
            {AbsoluteOffset = new Point(parent.Rect.Right - parent.Rect.Width, button.Rect.Bottom)};
            
        return new(rect);
    }
}

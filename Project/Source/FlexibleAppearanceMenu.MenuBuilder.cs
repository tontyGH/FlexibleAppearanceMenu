using Barotrauma;
using AppearanceCustomizationMenu = Barotrauma.CharacterInfo.AppearanceCustomizationMenu;
using Microsoft.Xna.Framework;
using System.Collections.Immutable;
using FlexibleAppearanceMenu.MenuSettings;

namespace FlexibleAppearanceMenu;
public partial class FlexibleAppearanceMenu
{

    private void BuildAppearanceMenu(AppearanceCustomizationMenu instance)
    {
        GUIComponent parentComponent = instance.parentComponent;
        parentComponent.ClearChildren();

        CharacterInfo info = instance.CharacterInfo; 
        float contentWidth = instance.HasIcon ? 0.75f : 1f;

        GUIListBox listBox = new(new RectTransform(new Vector2(contentWidth, 1f), parentComponent.RectTransform, Anchor.CenterLeft)) 
            {CanBeFocused = false, CanTakeKeyBoardFocus = false};
        
        GUIFrame content = listBox.Content;
        if(instance.HasIcon)
        {
            RectTransform rect = new(new Vector2(0.25f, 1f), parentComponent.RectTransform, Anchor.CenterRight) {RelativeOffset = new(-0.01f, 0f)};
            info.CreateIcon(rect);
        }

        foreach((Identifier identifier, CustomSetting setting) in _customSettings) {
            setting.Build(identifier, content, () => {
                instance.RecreateFrameContents();
                info.RefreshHead();
                instance.OnHeadSwitch(instance);
            });
        }

        GUIComponent menuCategory = UIBuilder.MenuCategory(info.Prefab.MenuCategoryVar, content);

        var tags = info.Prefab.VarTags[info.Prefab.MenuCategoryVar].Order(); // TODO figure out how this is shuffled again
        foreach(var tag in tags)
        {
            GUIButton button = UIBuilder.MenuCategoryButton(tag, menuCategory);
            button.Selected = info.Head.Preset.TagSet.Contains(tag);
            // TODO head selection
        }

        #region Face Accessories

        HashSet<WearableType> foundWearables = [];
        void BuildAccessoryCategory(WearableType type, string label, Func<int> getter, Action<int> setter)
        {
            var count = info.CountValidAttachmentsOfType(type);
            if(count > 0)
            {
                foundWearables.Add(type);
                var slider = UIBuilder.SliderCategory(label.ToIdentifier(), content, getter(), count);
                slider.OnMoved += (scrollBar, pos) =>
                {
                    setter((int)scrollBar.BarScrollValue);
                    info.RefreshHead();
                    return true;
                };
            }
            else
            {
                setter(0);
            }
        }
        
        BuildAccessoryCategory(WearableType.Hair, "FaceAttachment.Hair", () => info.Head.HairIndex, (index) => info.Head.HairIndex = index);
        BuildAccessoryCategory(WearableType.Beard, "FaceAttachment.Beard", () => info.Head.BeardIndex, (index) => info.Head.BeardIndex = index);
        BuildAccessoryCategory(WearableType.Moustache, "FaceAttachment.Moustache", () => info.Head.MoustacheIndex, (index) => info.Head.MoustacheIndex = index);
        BuildAccessoryCategory(WearableType.FaceAttachment, "FaceAttachment.Accessories", () => info.Head.FaceAttachmentIndex, (index) => info.Head.FaceAttachmentIndex = index);

        if(foundWearables.Contains(WearableType.Hair))
        {
           UIBuilder.ColorCategory("Customization.HairColor".ToIdentifier(), content, [.. info.HairColors.Select((tuple) => tuple.Color)],
                () => info.Head.HairColor, (color) => info.Head.HairColor = color); 
        }

        if(foundWearables.Contains(WearableType.Beard) || foundWearables.Contains(WearableType.Moustache))
        {
           UIBuilder.ColorCategory("Customization.FacialHairColor".ToIdentifier(), content, [.. info.FacialHairColors.Select((tuple) => tuple.Color)],
                () => info.Head.FacialHairColor, (color) => info.Head.FacialHairColor = color); 
        }

        UIBuilder.ColorCategory("Customization.SkinColor".ToIdentifier(), content, [.. info.SkinColors.Select((tuple) => tuple.Color)], 
            () => info.Head.SkinColor, color => info.Head.SkinColor = color);

        #endregion

        #region Randomization

        RectTransform randomizeButtonRect = new(Vector2.One * 0.12f, parentComponent.RectTransform, Anchor.BottomRight, scaleBasis: ScaleBasis.Smallest)
            {RelativeOffset = new(0.01f, 0.005f)};
        
        instance.RandomizeButton = new GUIButton(randomizeButtonRect, style: "RandomizeButton");
        instance.RandomizeButton.OnClicked += (_,_) =>
        {
            var heads = info.Prefab.Heads;

            var randNum = Rand.Int(heads.Length, Rand.RandSync.Unsynced) + 1;
            var headPreset = heads[randNum];

            info.Head = new CharacterInfo.HeadInfo(info, headPreset);
            info.SetAttachments(Rand.RandSync.Unsynced);
            info.SetColors(Rand.RandSync.Unsynced);

            instance.RecreateFrameContents();
            info.RefreshHead();
            instance.OnHeadSwitch?.Invoke(instance);
            return false;
        };

        #endregion
    }
}
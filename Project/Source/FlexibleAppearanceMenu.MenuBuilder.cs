using Barotrauma;
using AppearanceCustomizationMenu = Barotrauma.CharacterInfo.AppearanceCustomizationMenu;
using Microsoft.Xna.Framework;
using FlexibleAppearanceMenu.Settings;

namespace FlexibleAppearanceMenu;
public partial class FlexibleAppearanceMenu {
    private void BuildAppearanceMenu(AppearanceCustomizationMenu instance) {
        GUIComponent parentComponent = instance.parentComponent;
        parentComponent.ClearChildren();

        CharacterInfo info = instance.CharacterInfo; 
        float contentWidth = instance.HasIcon ? 0.75f : 1f;

        GUIListBox listBox = new(new RectTransform(new Vector2(contentWidth, 1f), parentComponent.RectTransform, Anchor.CenterLeft)) 
            {CanBeFocused = false, CanTakeKeyBoardFocus = false};
        
        GUIFrame content = listBox.Content;
        if(instance.HasIcon) {
            RectTransform rect = new(new Vector2(0.25f, 1f), parentComponent.RectTransform, Anchor.CenterRight) {RelativeOffset = new(-0.01f, 0f)};
            info.CreateIcon(rect);
        }

        // TODO: The idea is that eventually every setting goes in here and we just generate from this list
        // Getting this to work will take some elbow grease
        foreach((Identifier identifier, CustomSetting setting) in MenuSettings._customSettings) {
            setting.Build(identifier, content, info, instance, () => {
                instance.RecreateFrameContents();
                info.RefreshHead();
                instance.OnHeadSwitch(instance);
            });
        }

        GUIComponent menuCategory = UIBuilder.MenuCategory(info.Prefab.MenuCategoryVar, content);

        var tags = info.Prefab.VarTags[info.Prefab.MenuCategoryVar].Order(); // TODO figure out how this is shuffled again
        foreach(var tag in tags) {
            GUIButton button = UIBuilder.MenuCategoryButton(tag, menuCategory);
            button.Selected = info.Head.Preset.TagSet.Contains(tag);
            button.OnClicked += (button,_) => {
                instance.HeadSelectionList ??= UIBuilder.HeadSelectionList(parentComponent, button, info.HeadSprite);
                return OpenHeadSelection(button, tag, instance.HeadSelectionList, info, OnHeadSelected);
            };
        }

        #region Face Accessories

        HashSet<WearableType> foundWearables = [];
        void BuildAccessoryCategory(WearableType type, string label, Func<int> getter, Action<int> setter) {
            var count = info.CountValidAttachmentsOfType(type);
            if(count > 0) {
                if(count > 1) {
                    foundWearables.Add(type);
                }
                var slider = UIBuilder.SliderCategory(label.ToIdentifier(), content, getter(), count);
                slider.OnMoved += (scrollBar, pos) => {
                    setter((int)scrollBar.BarScrollValue);
                    info.RefreshHead();
                    return true;
                };
            }
            else {
                setter(0);
            }
        }
        
        BuildAccessoryCategory(WearableType.Hair, "FaceAttachment.Hair", () => info.Head.HairIndex, (index) => info.Head.HairIndex = index);
        BuildAccessoryCategory(WearableType.Beard, "FaceAttachment.Beard", () => info.Head.BeardIndex, (index) => info.Head.BeardIndex = index);
        BuildAccessoryCategory(WearableType.Moustache, "FaceAttachment.Moustache", () => info.Head.MoustacheIndex, (index) => info.Head.MoustacheIndex = index);
        BuildAccessoryCategory(WearableType.FaceAttachment, "FaceAttachment.Accessories", () => info.Head.FaceAttachmentIndex, (index) => info.Head.FaceAttachmentIndex = index);

        if(foundWearables.Contains(WearableType.Hair)) {
           UIBuilder.ColorCategory("Customization.HairColor".ToIdentifier(), content, [.. info.HairColors.Select((tuple) => tuple.Color)],
                () => info.Head.HairColor, (color) => info.Head.HairColor = color); 
        }

        if(foundWearables.Contains(WearableType.Beard) || foundWearables.Contains(WearableType.Moustache)) {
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
        instance.RandomizeButton.OnClicked += (_,_) => {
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

        void OnHeadSelected(CharacterInfo.HeadPreset newInfo) {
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
        }
    }

    private bool OpenHeadSelection(GUIButton button, Identifier tag, GUIListBox list, CharacterInfo info, Action<CharacterInfo.HeadPreset> switchHead) {
        if(info.HeadSprite is null) {
            Barotrauma.DebugConsole.ThrowError("Tried to select a head when CharacterInfo.HeadSprite is null");
            return false;
        }

        list.Visible = true;
        list.Content.ClearChildren();

        _ = new GUIFrame(
            new(new Vector2(1.25f), list.ContentBackground.RectTransform, Anchor.Center),
            "OuterGlow",
            Color.Black
        ) { UserData = "outerglow", CanBeFocused = false };

        ContentXElement? headElement = info.Ragdoll.MainElement.Elements().FirstOrDefault((value) => value.GetAttributeString("type", "").ToLower() == "head");
        if(headElement is null) {
            Barotrauma.DebugConsole.ThrowError($"{info.Ragdoll.FileName} does not have a \"head\" element");
            return false;
        }

        var headSpriteElement = headElement.GetChildElement("sprite")!;
        var spritePathWithTags = headSpriteElement.GetAttributeContentPath("texture")!;

        var heads = info.Prefab.Heads.Where((head) => head.TagSet.Contains(tag)).ToArray();
        if(heads.Length == 0) {
            return false;
        }
        if(heads.Length == 1) {
            switchHead(heads[0]);
            return false;
        }

        CharacterInfoPrefab prefab = info.Prefab;
        GUILayoutGroup row = null!;
        int itemsInRow = 0;
        foreach(var head in heads) {
            // TODO: maybe do some caching here?
            var spritePath = prefab.ReplaceVars(spritePathWithTags.Value, head);
            if(!File.Exists(spritePath)) {

                continue;
            }

            var headSprite = new Sprite(headSpriteElement, "", spritePath);
            headSprite.SourceRect = new(CharacterInfo.CalculateOffset(headSprite, head.SheetIndex.ToPoint()), headSprite.SourceRect.Size);

            // add to characterSprites

            if(itemsInRow >= 4 || row is null) {
                itemsInRow = 0;
                row = new(new(new Vector2(1f, 1f/3f), list.Content.RectTransform), true)
                    {UserData = head.MenuCategory, Visible = true};
            }

            GUIButton headButton = new(new(new Vector2(0.25f, 1f), row.RectTransform), style: "ListBoxElementSquare")
            {
                UserData = head,
                Selected = info.Head.Preset == head,
                Visible = true,
                OutlineColor = Color.White * 0.5f,
                PressedColor = Color.White * 0.5f,
                OnClicked = (_, data) => {switchHead((CharacterInfo.HeadPreset)data); return false;},
            };

            GUIImage _ = new(new(Vector2.One, headButton.RectTransform), headSprite, true);
            itemsInRow++;
        }
        return false;
    }
}
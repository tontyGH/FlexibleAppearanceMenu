local _settingsClass = LuaUserData.CreateStatic("LuaExtension.Extension+MenuSettingsProxy")

local FAM = {}

---@param labelTag Barotrauma.Identifier
---@param options Barotrauma.Identifier[]
---@param getSprite fun(userdata: Barotrauma.Identifier) : Barotrauma.Sprite
---@param isSelected fun(userdata: Barotrauma.Identifier, character_info: Barotrauma.CharacterInfo, instance: Barotrauma.CharacterInfo.AppearanceCustomizationMenu, button: Barotrauma.GUIComponent) : boolean
---@param onSelected fun(userdata: Barotrauma.Identifier, character_info: Barotrauma.CharacterInfo, instance: Barotrauma.CharacterInfo.AppearanceCustomizationMenu, button: Barotrauma.GUIComponent) : boolean
---@return boolean
function FAM.AddListSetting(labelTag, options, getSprite, isSelected, onSelected)
	return _settingsClass.AddListSetting(labelTag, options, getSprite, isSelected, onSelected)
end

return FAM
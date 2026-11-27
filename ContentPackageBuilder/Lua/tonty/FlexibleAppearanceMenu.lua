local _settingsClass = LuaUserData.CreateStatic("FlexibleAppearanceMenu.Dependencies.LuaDependency+MenuSettingsProxy")

local FAM = {}

-- ---@type { [Barotrauma.Identifier] : FlexibleAppearanceMenu.Setting }
-- FAM.CustomSettings = setmetatable({}, {
-- 	__index = _settingsClass.CustomSettings,
-- 	__newindex = function() error("don't edit CustomSettings directly! naughty naughty boy") end
-- })

---@param labelTag Barotrauma.Identifier
---@param options Barotrauma.Identifier[]
---@param getSprite fun(userdata: Barotrauma.Identifier) : Barotrauma.Sprite
---@param isSelected fun(userdata: Barotrauma.Identifier) : boolean
---@param onSelected fun(userdata: Barotrauma.Identifier ) : boolean
---@return boolean
function FAM.AddListSetting(labelTag, options, getSprite, isSelected, onSelected)
	return _settingsClass.AddListSetting(labelTag, options, getSprite, isSelected, onSelected)
end

return FAM
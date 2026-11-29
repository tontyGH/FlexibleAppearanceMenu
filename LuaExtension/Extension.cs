using FlexibleAppearanceMenu;
using Plugin = FlexibleAppearanceMenu.FlexibleAppearanceMenu;
using FlexibleAppearanceMenu.Dependencies;
using Barotrauma;
using MoonSharp.Interpreter;
using Microsoft.Xna.Framework;
using System.Collections.Immutable;
using FlexibleAppearanceMenu.Settings;
using System.Collections;
using Barotrauma.Plugins;
using HarmonyLib;

namespace LuaExtension;

public class Extension : IDependency<Plugin> {
    private static Color LogColor = new(0, 162, 255);

    public static Identifier Identifier => "luaforbarotrauma".ToIdentifier();
    internal static IDebugConsole _debugConsole = null!;
    private static IDebugConsole DebugConsole => _debugConsole;

    Plugin _plugin = null!;
    static SettingsBundle _luaSettings = null!;

    public void Init(Plugin plugin) {
        _plugin = plugin;
        _debugConsole = Plugin.DebugConsole;

        _luaSettings = MenuSettings.AddBundle("LuaSettings");
        UserData.RegisterType(typeof(MenuSettingsProxy));

        LuaEventHandler.Patch();
        LuaEventHandler.ReloadAllPackagesEvent += Reset;

        DebugConsole.NewMessage("[LUA] Initialized extension!", LogColor);
    }

    public void Reset() {
        DebugConsole.NewMessage("[LUA] Resetting...", LogColor);
        _luaSettings.ClearSettings();
    }

    public void Dispose() {
        LuaEventHandler.Unpatch();
        UserData.UnregisterType(typeof(MenuSettingsProxy), true);
        _luaSettings.Dispose();
        _luaSettings = null!;

        DebugConsole.NewMessage("[Lua] Disposed extension!", LogColor);
        _debugConsole = null!;
        _plugin = null!;
    }

    /// <summary>
    /// Instance dedicated to handling LuaCs events.
    /// </summary>
    private static class LuaEventHandler {
        internal const string PatchCategory = "__FLEXIBLELUAPATCHES";
        private static Harmony Harmony = null!;

        public delegate void EventAction();
        public static event EventAction? ReloadAllPackagesEvent;

        internal static void Patch() {
            Harmony = new(PatchCategory);

            Harmony.Patch(
                original: AccessTools.PropertySetter(typeof(LuaCsSetup), nameof(LuaCsSetup.CurrentRunState)), 
                postfix: new HarmonyMethod(typeof(LuaEventHandler), nameof(__OnLuaRunStateChanged))
            );

            DebugConsole.NewMessage("[LUA] Events patched", LogColor);
        }

        internal static void Unpatch() {
            ReloadAllPackagesEvent = null;

            Harmony.UnpatchSelf();
            Harmony = null!;
            DebugConsole.NewMessage("[LUA] Events unpatched", LogColor);
        }

        private static void __OnLuaRunStateChanged() {
            if(LuaCsSetup.Instance.CurrentRunState <= RunState.Unloaded) {
                ReloadAllPackagesEvent?.Invoke();
            }
        }
    }

    private static class MenuSettingsProxy {
        public static IReadOnlyList<CustomSetting> CustomSettings => MenuSettings.AllSettings;

        public static bool AddListSetting(Identifier settingLabel, Table optionsTable, Closure getSpriteClosure, Closure isSelectedClosure, Closure onSelectedClosure) {
            LuaList<Identifier> options = new(optionsTable);
            Sprite getSprite(Identifier ident) => WrapScriptCall<Sprite>(getSpriteClosure, ident)!;
            bool isSelected(Identifier ident, CharacterInfo info, CharacterInfo.AppearanceCustomizationMenu instance, GUIComponent parent) => WrapScriptCall<bool>(isSelectedClosure, ident, info, instance, parent);
            bool onSelected(Identifier ident, CharacterInfo info, CharacterInfo.AppearanceCustomizationMenu instance, GUIComponent parent) => WrapScriptCall<bool>(onSelectedClosure, ident, info, instance, parent);

            return _luaSettings.AddListSetting(settingLabel, 0, options, getSprite, isSelected, onSelected) is not null; //FIXME
        }

        public static bool AddMenuSetting(Identifier settingLabel, Table optionsTable, Closure isSelectedClosure, Closure onSelectedClosure) {
            
            return false;
        }

        private static R? WrapScriptCall<R>(Closure func, params object[] args) {
            try {
                return func.Call(args).ToObject<R>();
            }
            catch(Exception e) {
                LuaCsSetup.Instance.Logger.HandleException(e);
                return default;
            }
        }
    }
}

// TODO
[HarmonyPatch]
file static class OnLuaRunStateChanged {
    static void Postfix(ref RunState __result) {
        if(__result is RunState.Unloaded) {
            
        }
    }
}

file class LuaList<T>(Table _table) : IList<T>, IReadOnlyList<T> {
    private Table table = _table;
    private Script script => table.OwnerScript;

    public T this[int index] 
    { 
        get => (T?)ResolveMetaMethod("__index", DynValue.FromObject(script, table), DynValue.NewNumber(index))?.ToObject() ?? table.Get(index).ToObject<T>(); 

        set {
            var newindex = ResolveMetaMethod("__newindex", DynValue.FromObject(script, table), DynValue.NewNumber(index), DynValue.FromObject(script, value));
            if(newindex is null) {
                table.Set(index, DynValue.FromObject(table.OwnerScript, value));
            }
        }
    }

    public int Count => (int)(ResolveMetaMethod("__len", DynValue.FromObject(table.OwnerScript, table))?.Number ?? 0);

    public bool IsReadOnly => false;

    public void Add(T item) => table.Append(DynValue.FromObject(table.OwnerScript, item));

    public void Clear() => table.Clear();

    public bool Contains(T item) => table.Values.FirstOrDefault((value) => value.ToObject().Equals(item)) is not null;

    public void CopyTo(T[] array, int arrayIndex) => throw new NotImplementedException(); //table.Values.Skip(arrayIndex).Select((value) => value.ToObject<T>());

    public int IndexOf(T item) => throw new NotImplementedException();

    public void Insert(int index, T item) => throw new NotImplementedException();

    public bool Remove(T item) => table.Pairs.Any((value) => {
        if(value.Value.ToObject().Equals(item)) {
            table.Remove(value.Key);
            return true;
        }
        return false;
    });

    public void RemoveAt(int index) => table.Remove(index);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public IEnumerator<T> GetEnumerator() {
        var ipairs = ResolveMetaMethod("__ipairs", DynValue.FromObject(table.OwnerScript, table));

        if(ipairs is null || ipairs.IsNil()) {
            foreach(T value in table.Pairs.Select((keyval) => keyval.Value.ToObject<T>())) {
                yield return value;
            }
            yield break;
        }

        DynValue iterator = ipairs.Tuple[0];
        DynValue state = ipairs.Tuple[1];
        DynValue control = ipairs.Tuple[2];

        DynValue next;
        while((next = table.OwnerScript.Call(iterator, state, control)).Tuple?[0].IsNotNil() ?? false) {
            control = next.Tuple[0];
            DynValue value = next.Tuple[1];

            yield return value.ToObject<T>();
        }
    }

    private DynValue? ResolveMetaMethod(string methodIdent, params DynValue[] args) {
        var metamethod = table.MetaTable.Get(methodIdent);
        if(metamethod.IsNil() || metamethod.Function is null) {
            // FlexibleAppearanceMenu.DebugConsole.NewMessage($"{methodIdent} doesn't exist :(", Microsoft.Xna.Framework.Color.Lime);
            return null;
        }

        var result = table.OwnerScript.Call(metamethod, args);
        return result;
    }
}
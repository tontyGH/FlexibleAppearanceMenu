using System.Collections;
using System.Collections.Immutable;
using Barotrauma;
using Barotrauma.LuaCs.Events;
using FlexibleAppearanceMenu.Settings;
using Microsoft.Xna.Framework;
using MoonSharp.Interpreter;

namespace FlexibleAppearanceMenu.Dependencies;

internal static class LuaDependency { 
    static HashSet<Identifier> _registeredSettings = [];
    static LuaEventHandler _eventHandler = null!;

    public static Action Init(FlexibleAppearanceMenu plugin) {
        UserData.RegisterType(typeof(MenuSettingsProxy));
        _eventHandler = new();
        _eventHandler.ReloadAllPackagesEvent += Reset;
        return Dispose;
    }

    private static void Reset() {
        FlexibleAppearanceMenu.DebugConsole.NewMessage("Lua configuration requested to be reset", Color.Aquamarine);
        MenuSettings.RemoveSetting([.. _registeredSettings]);
    }

    private static void Dispose() {
        Reset();
        _eventHandler.Dispose();
        _eventHandler = null!;
        UserData.UnregisterType(typeof(MenuSettingsProxy), true);
    }

    /// <summary>
    /// Instance dedicated to handling LuaCs events.
    /// </summary>
    private class LuaEventHandler : IDisposable, IEventReloadAllPackages {

        public delegate void EventAction();
        public event EventAction? ReloadAllPackagesEvent;

        public LuaEventHandler() {
            LuaCsSetup.Instance.EventService.Subscribe<IEventReloadAllPackages>(this);
            FlexibleAppearanceMenu.DebugConsole.NewMessage("Lua event handler loaded", Color.Aquamarine);
        }

        public void Dispose() {
            LuaCsSetup.Instance.EventService.Unsubscribe<IEventReloadAllPackages>(this);
            ReloadAllPackagesEvent = null;
            FlexibleAppearanceMenu.DebugConsole.NewMessage("Lua event handler disposed", Color.Aquamarine);
        }

        // FIXME: This genuinely just refuses to run. I'm baffled by this
        public void OnReloadAllPackages() {
            ReloadAllPackagesEvent?.Invoke();
        }
    }

    private static class MenuSettingsProxy {
        public static ImmutableDictionary<Identifier, CustomSetting> CustomSettings => MenuSettings.CustomSettings;

        public static bool AddListSetting(Identifier settingLabel, Table optionsTable, Closure getSpriteClosure, Closure isSelectedClosure, Closure onSelectedClosure) {
            LuaList<Identifier> options = new(optionsTable);
            Sprite getSprite(Identifier ident) => WrapScriptCall<Sprite>(getSpriteClosure, ident);
            bool isSelected(Identifier ident) => WrapScriptCall<bool>(isSelectedClosure, ident);
            bool onSelected(Identifier ident) => WrapScriptCall<bool>(onSelectedClosure, ident);

            return MenuSettings.AddListSetting(settingLabel, options, getSprite, isSelected, onSelected);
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

file class LuaList<T>(Table _table) : IList<T> {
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
            FlexibleAppearanceMenu.DebugConsole.NewMessage($"{methodIdent} doesn't exist :(", Microsoft.Xna.Framework.Color.Lime);
            return null;
        }

        var result = table.OwnerScript.Call(metamethod, args);
        return result;
    }
}

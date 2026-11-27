using System.Collections;
using System.Collections.Immutable;
using System.Drawing;
using Barotrauma;
using Barotrauma.Extensions;
using FlexibleAppearanceMenu.Settings;
using Lidgren.Network;
using MoonSharp.Interpreter;
using MoonSharp.Interpreter.Interop;

namespace FlexibleAppearanceMenu.Dependencies;

internal static class LuaDependency {
    public static Action Init(FlexibleAppearanceMenu plugin) {
        UserData.RegisterType(typeof(MenuSettingsProxy));
        return Dispose;
    }

    private static void Dispose() {
        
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
        if(result.IsNil()) {
            FlexibleAppearanceMenu.DebugConsole.NewMessage($"{methodIdent} returned nothing :(", Microsoft.Xna.Framework.Color.Lime);
        }
        else {
            FlexibleAppearanceMenu.DebugConsole.NewMessage($"{methodIdent} :)", Microsoft.Xna.Framework.Color.Lime);
        }

        return result;
    }
}

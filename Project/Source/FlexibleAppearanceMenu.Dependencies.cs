using Barotrauma;
using FlexibleAppearanceMenu.Dependencies;
using Microsoft.Xna.Framework;
using System.Reflection;
using System.Runtime.Loader;

namespace FlexibleAppearanceMenu;
public partial class FlexibleAppearanceMenu {
    private readonly List<IDependency<FlexibleAppearanceMenu>> _dependencies = [];
    private Assembly _assembly = null!;
    private AssemblyLoadContext _assemblyContext = null!;
    private Assembly Assembly => _assembly ?? Assembly.GetExecutingAssembly();
    private AssemblyLoadContext AssemblyContext => _assemblyContext ?? AssemblyLoadContext.GetLoadContext(Assembly)!;

    private void MountDependencies() {
        TryMountDependency("luaforbarotrauma".ToIdentifier(), "LuaExtension.dll", "LuaExtension.Extension");
    }

    private void UnmountDependencies() {
        foreach(var cleanup in _dependencies) {
           cleanup.Dispose();
        }
        _dependencies.Clear();
        _assembly = null!;
    }

    private void TryMountDependency(Identifier identifier, string assemblyName, string className) {
        if(!ContentPackageRetrievalService.IsDependencyPresent(identifier)) {
            return;
        }
        try {
            var luaAssembly = AssemblyContext.LoadFromAssemblyPath(Path.Join(
                Assembly.Location[..^Path.GetFileName(Assembly.Location).Length],
                "LuaExtension.dll"
            ));

            var extensionType = luaAssembly.GetType(className, true)!;
            var luaDependency = (IDependency<FlexibleAppearanceMenu>)Activator.CreateInstance(extensionType)!;
            luaDependency.Init(this);
            _dependencies.Add(luaDependency);
        }
        catch(Exception e) {
            DebugConsole.ThrowError($"Failed to mount {assemblyName}", e);
        }
    }
}


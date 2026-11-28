using Barotrauma.Plugins;

namespace FlexibleAppearanceMenu.Dependencies;

public interface IDependency<PluginType> : IDisposable where PluginType : IBarotraumaPlugin {
    void Init(PluginType plugin);
}
using Meitou.Game.Modding.Content;
using Meitou.Simulation;

namespace Meitou.Game.Modding.Systems;

/// <summary>
/// A general-purpose code system; any number of types may derive from it in one Mod.
/// </summary>
public abstract class ModSystem : ModType
{
    protected override void ValidateType()
    {
        base.ValidateType();
    }

    protected override void Register()
    {
        SystemLoader.Add(this);
    }

    public virtual void OnModLoad() { }

    public virtual void OnModUnload() { }

    public virtual void PostSetupContent() { }

    /// <summary>
    /// Captures this system's world state into the save sidecar data. Keys written here should be namespaced with
    /// <see cref="ModType.FullName"/> so two systems cannot overwrite each other.
    /// </summary>
    public virtual void SaveWorldData(World world, IDictionary<string, byte[]> files) { }

    /// <summary>Restores the world state captured by <see cref="SaveWorldData"/> for the loaded world.</summary>
    public virtual void LoadWorldData(World world, IReadOnlyDictionary<string, byte[]> files) { }

    /// <summary>Called after a save folder has been written on the host thread.</summary>
    public virtual void OnSaveWritten(string folder) { }
}

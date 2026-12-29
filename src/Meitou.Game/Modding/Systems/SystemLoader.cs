using Meitou.Game.Modding.Content;
using Meitou.Game.Modding.Loaders;

namespace Meitou.Game.Modding.Systems;

/// <summary>
/// Collects and calls the lifecycle hooks of <see cref="ModSystem"/> instances.
/// </summary>
public static class SystemLoader
{
    private static readonly SystemContentLoader Content = new();

    internal static readonly Dictionary<Mod, List<ModSystem>> SystemsByMod = [];

    internal static IReadOnlyList<ModSystem> Systems => Content.Items;

    internal static void Add(ModSystem modSystem)
    {
        Content.Register(modSystem);

        if (!SystemsByMod.TryGetValue(modSystem.Mod, out List<ModSystem>? systems))
            SystemsByMod[modSystem.Mod] = systems = [];

        systems.Add(modSystem);
    }

    internal static void Unload()
    {
        Content.Unload();
        SystemsByMod.Clear();
    }

    internal static void OnModLoad(Mod mod)
    {
        if (!SystemsByMod.TryGetValue(mod, out List<ModSystem>? systems))
            return;

        foreach (ModSystem system in systems)
            system.OnModLoad();
    }

    internal static void OnModUnload(Mod mod)
    {
        if (!SystemsByMod.TryGetValue(mod, out List<ModSystem>? systems))
            return;

        foreach (ModSystem system in systems)
            system.OnModUnload();
    }

    internal static void PostSetupContent(Mod mod)
    {
        if (!SystemsByMod.TryGetValue(mod, out List<ModSystem>? systems))
            return;

        foreach (ModSystem system in systems)
            system.PostSetupContent();
    }
}

/// <summary>
/// The Loader that owns the registered <see cref="ModSystem"/> instances.
/// </summary>
internal sealed class SystemContentLoader : Loader<ModSystem>
{
}


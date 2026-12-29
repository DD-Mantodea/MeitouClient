using System.Reflection;
using Meitou.Game.Modding.Content;
using Meitou.Game.Modding.Core;
using Meitou.Game.Modding.Loaders;
using Meitou.Game.Modding.Systems;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding;

/// <summary>
/// Loads code-mod packages, builds their content, and unloads the whole generation.
/// </summary>
public static class ModLoader
{
    public static Mod[] Mods { get; private set; } = [];

    /// <summary>
    /// Whether the host is a dedicated or listen server for auto-load side filtering.
    /// </summary>
    public static bool IsServer { get; set; }

    /// <summary>
    /// Loads every package path as one generation and returns its Mod roots.
    /// </summary>
    public static Mod[] Load(IReadOnlyList<string> packagePaths)
    {
        ArgumentNullException.ThrowIfNull(packagePaths);

        Unload();

        try
        {
            var packages = new KenshiModFile[packagePaths.Count];

            for (int i = 0; i < packagePaths.Count; i++)
            {
                string path = packagePaths[i];

                if (string.IsNullOrWhiteSpace(path))
                    throw new ArgumentException("A package path is required.", nameof(packagePaths));

                packages[i] = new KenshiModFile(System.IO.Path.GetFullPath(path));
            }

            AssemblyManager.Load(packages);

            var mods = new List<Mod>(packages.Length);

            foreach (KenshiModFile package in packages)
            {
                string name = package.Name
                    ?? throw new InvalidDataException($"Package '{package.Path}' has no name.");

                mods.Add(CreateMod(package, AssemblyManager.GetAssembly(name)));
            }

            Mods = [.. mods];
            LoadContent();

            return Mods;
        }
        catch
        {
            Unload();
            throw;
        }
    }

    /// <summary>
    /// Unloads Mod hooks and content in reverse order, clears global lookups, then requests ALC unloading.
    /// </summary>
    public static void Unload()
    {
        for (int i = Mods.Length - 1; i >= 0; i--)
            Mods[i].UnloadContent();

        SystemLoader.Unload();
        FrameLoader.Unload();
        SettingsLoader.Unload();
        TickSystemLoader.Clear();
        DialogueConditionLoader.Clear();
        DialogueEffectLoader.Clear();
        CombatMoveLoader.Clear();
        ItemUseLoader.Clear();
        JobLoader.Clear();
        GoalLoader.Clear();
        TaskTypeLoader.Clear();
        FurnitureLoader.Clear();
        CommandLoader.Clear();
        SnapshotExtraLoader.Clear();
        ContentCache.Unload();
        TypeCaching.Clear();
        Mods = [];

        AssemblyManager.Unload();
    }

    internal static bool IsSideActive(ModSide side)
    {
        if (side is ModSide.Both or ModSide.NoSync)
            return true;

        return side == ModSide.Server ? IsServer : !IsServer;
    }

    private static Mod CreateMod(KenshiModFile package, Assembly assembly)
    {
        Type[] candidates = [.. AssemblyManager.GetLoadableTypes(assembly).Where(type => type.IsSubclassOf(typeof(Mod)) && !type.IsAbstract && !type.ContainsGenericParameters)];

        if (candidates.Length > 1)
            throw new InvalidDataException($"Package '{package.Name}' has multiple Mod classes: {string.Join(", ", candidates.Select(type => type.FullName))}.");

        Mod mod = candidates.Length == 1
            ? (Mod)Activator.CreateInstance(candidates[0], nonPublic: true)!
            : new Mod();

        mod.File = package;
        mod.Code = assembly;
        mod.MeitouVersion = typeof(Mod).Assembly.GetName().Version;

        return mod;
    }

    private static void LoadContent()
    {
        foreach (Mod mod in Mods)
        {
            mod.Loading = true;

            try
            {
                mod.AutoLoad();
                mod.Load();
            }
            finally
            {
                mod.Loading = false;
            }
        }

        foreach (Mod mod in Mods)
        {
            SystemLoader.OnModLoad(mod);
        }

        ContentCache.ContentLoadingFinished = true;

        foreach (Mod mod in Mods)
            mod.SetupContent();

        foreach (Mod mod in Mods)
        {
            SystemLoader.PostSetupContent(mod);
            mod.PostSetupContent();
        }
    }
}

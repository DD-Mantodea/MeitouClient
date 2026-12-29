using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

namespace Meitou.Game.Modding.Core;

/// <summary>
/// Loads code-mod assemblies into collectible per-mod contexts.
/// </summary>
public static class AssemblyManager
{
    private static readonly Dictionary<string, ModLoadContext> LoadedModContexts = new(StringComparer.Ordinal);

    private static readonly List<WeakReference<AssemblyLoadContext>> OldLoadContexts = [];

    private static readonly object LoadLock = new();

    /// <summary>
    /// One Mod's assemblies and their dependency contexts.
    /// </summary>
    private class ModLoadContext : AssemblyLoadContext
    {
        /// <summary>
        /// The package whose code is loaded by this context.
        /// </summary>
        public readonly KenshiModFile ModFile;

        /// <summary>
        /// The contexts whose exported assemblies this Mod may use.
        /// </summary>
        public List<ModLoadContext> Dependencies = [];

        /// <summary>
        /// The loaded Mods that depend on this context, when tracked by a later loader stage.
        /// </summary>
        public List<ModLoadContext>? Dependents;

        /// <summary>
        /// The package's main assembly.
        /// </summary>
        public Assembly? Assembly;

        /// <summary>
        /// Every assembly loaded from this package, by simple name.
        /// </summary>
        public new Dictionary<string, Assembly> Assemblies = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>
        /// The original bytes of this package's assemblies, kept for metadata-only inspection.
        /// </summary>
        public Dictionary<string, byte[]> AssemblyBytes = [with(StringComparer.OrdinalIgnoreCase)];

        /// <summary>
        /// The runtime types successfully discovered for each loaded package assembly.
        /// </summary>
        public Dictionary<Assembly, Type[]>? LoadableTypes;

        /// <summary>
        /// The number of assembly and symbol bytes loaded into this context.
        /// </summary>
        public long BytesLoaded;

        /// <summary>
        /// Creates a collectible context named after its package.
        /// </summary>
        public ModLoadContext(KenshiModFile modFile) : base(modFile.Name ?? throw new InvalidDataException("A package name is required before loading its code."), isCollectible: true)
        {
            ModFile = modFile;

            Unloading += OnUnloading;
        }

        /// <summary>
        /// Clears context-owned references before the runtime collects the context.
        /// </summary>
        private void OnUnloading(AssemblyLoadContext _)
        {
            Dependencies.Clear();

            Dependents?.Clear();

            Dependents = null;

            Assembly = null;

            Assemblies.Clear();

            AssemblyBytes.Clear();

            LoadableTypes = null;
        }

        /// <summary>
        /// Adds another Mod's context to this Mod's assembly lookup chain.
        /// </summary>
        public void AddDependency(ModLoadContext dependency)
        {
            ArgumentNullException.ThrowIfNull(dependency);

            Dependencies.Add(dependency);
        }

        /// <summary>
        /// Loads the package's conventional main assembly and all root <c>lib/*.dll</c> entries.
        /// </summary>
        public void LoadAssemblies()
        {
            string? packageName = ModFile.Name;

            if (string.IsNullOrWhiteSpace(packageName))
                throw new InvalidDataException("A package name is required to locate its main assembly.");

            LoadAssemblies(packageName + ".dll", DiscoverLibraryAssemblies());
        }

        /// <summary>
        /// Loads the named private libraries first, then the main assembly and its optional PDB.
        /// </summary>
        public void LoadAssemblies(string mainAssemblyEntry, IEnumerable<string>? libraryEntries = null)
        {
            try
            {
                using (ModFile.Open())
                {
                    if (libraryEntries is not null)
                        foreach (string libraryEntry in libraryEntries)
                            LoadAssembly(RequireEntry(libraryEntry));

                    byte[] code = RequireEntry(mainAssemblyEntry);

                    byte[]? pdb = ModFile.GetBytes(System.IO.Path.ChangeExtension(mainAssemblyEntry, ".pdb"));

                    Assembly = LoadAssembly(code, pdb);
                }
            }
            catch (Exception e)
            {
                e.Data["mod"] = Name;

                throw;
            }
        }

        /// <summary>
        /// Lists private library entries from the package table in deterministic order.
        /// </summary>
        private IEnumerable<string> DiscoverLibraryAssemblies()
        {
            return ModFile
                .GetFileNames()
                .Where(name => name.StartsWith("lib/", StringComparison.OrdinalIgnoreCase)
                    && name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Reads a required entry from the package or reports its missing path.
        /// </summary>
        private byte[] RequireEntry(string entryName)
        {
            return ModFile.GetBytes(entryName)
                ?? throw new InvalidDataException($"Package '{Name}' does not contain entry '{entryName}'.");
        }

        /// <summary>
        /// Loads one assembly from bytes, records its original bytes and counts its size.
        /// </summary>
        private Assembly LoadAssembly(byte[] code, byte[]? pdb = null)
        {
            using var codeStream = new MemoryStream(code, writable: false);

            using var pdbStream = pdb is null ? null : new MemoryStream(pdb, writable: false);

            Assembly asm = LoadFromStream(codeStream, pdbStream);

            string name = asm.GetName().Name
                ?? throw new InvalidDataException($"An assembly loaded from package '{Name}' has no simple name.");

            AssemblyBytes[name] = code;

            Assemblies[name] = asm;

            BytesLoaded += code.LongLength + (pdb?.LongLength ?? 0);

            return asm;
        }

        /// <summary>
        /// Resolves an assembly from this package first and from its dependencies when absent here.
        /// </summary>
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            return assemblyName.Name is not { } name
                ? null
                : Assemblies.TryGetValue(name, out Assembly? asm)
                    ? asm
                    : Dependencies.Select(dependency => dependency.Load(assemblyName))
                        .FirstOrDefault(found => found is not null);
        }

        /// <summary>
        /// Whether this Mod or a transitive dependency declares the given Mod name.
        /// </summary>
        internal bool IsModDependencyPresent(string name) =>
            name == Name || Dependencies.Any(dependency => dependency.IsModDependencyPresent(name));

        /// <summary>
        /// Drops the temporary copy of assembly bytes after metadata inspection has consumed them.
        /// </summary>
        internal void ClearAssemblyBytes()
        {
            AssemblyBytes.Clear();
        }
    }

    /// <summary>
    /// Returns every assembly loaded from the named package.
    /// </summary>
    public static IReadOnlyCollection<Assembly> GetAssemblies(string name) => GetContext(name).Assemblies.Values;

    /// <summary>
    /// Returns the main assembly of the named package.
    /// </summary>
    public static Assembly GetAssembly(string name) => GetContext(name).Assembly
        ?? throw new InvalidOperationException($"Mod '{name}' does not have a main assembly loaded.");

    /// <summary>
    /// Returns the runtime types of an assembly, including those cached for a Mod.
    /// </summary>
    public static Type[] GetLoadableTypes(Assembly assembly)
    {
        if (AssemblyLoadContext.GetLoadContext(assembly) is ModLoadContext context && context.LoadableTypes is not null)
            return context.LoadableTypes.TryGetValue(assembly, out Type[]? types) ? types : [];

        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type is not null).ToArray()!;
        }
    }

    /// <summary>
    /// Loads every package in a batch into a new collectible context and wires each declared dependency.
    /// </summary>
    public static IEnumerable<Assembly> Load(IReadOnlyList<KenshiModFile> mods)
    {
        var created = new List<ModLoadContext>();

        lock (LoadLock)
        {
            try
            {
                foreach (KenshiModFile mod in mods)
                {
                    string name = ReadName(mod);

                    if (LoadedModContexts.ContainsKey(name))
                        throw new InvalidOperationException($"A Mod named '{name}' is already loaded.");

                    var context = new ModLoadContext(mod);
                    created.Add(context);
                    LoadedModContexts.Add(name, context);
                }

                foreach (ModLoadContext context in created)
                {
                    context.LoadAssemblies();

                    context.LoadableTypes = context.Assemblies.Values.ToDictionary(
                        assembly => assembly,
                        GetLoadableTypes);
                }

                foreach (ModLoadContext context in created)
                    context.ClearAssemblyBytes();

                WireDependencies(created);

                return [.. created.Select(context => context.Assembly!)];
            }
            catch
            {
                foreach (ModLoadContext context in created)
                {
                    string name = context.ModFile.Name!;
                    if (LoadedModContexts.TryGetValue(name, out ModLoadContext? current) && ReferenceEquals(current, context))
                        LoadedModContexts.Remove(name);
                }

                UnloadContexts(created);
                throw;
            }
        }
    }

    /// <summary>
    /// Reads the package header when needed and returns its non-empty name.
    /// </summary>
    private static string ReadName(KenshiModFile mod)
    {
        if (mod.Name is null)
            using (mod.Open())
            {
            }

        return !string.IsNullOrWhiteSpace(mod.Name)
            ? mod.Name
            : throw new InvalidDataException($"Package '{mod.Path}' has no name.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    /// <summary>
    /// Requests unloading of all active contexts and forgets them.
    /// </summary>
    public static void Unload()
    {
        lock (LoadLock)
            UnloadLocked();
    }

    /// <summary>
    /// Unloads the active table while its caller holds the load lock.
    /// </summary>
    private static void UnloadLocked()
    {
        ModLoadContext[] contexts = [.. LoadedModContexts.Values];
        LoadedModContexts.Clear();
        UnloadContexts(contexts);
    }

    /// <summary>
    /// Tracks and requests unloading of the distinct contexts in a batch.
    /// </summary>
    private static void UnloadContexts(IEnumerable<ModLoadContext> contexts)
    {
        var requested = new HashSet<ModLoadContext>();
        foreach (ModLoadContext context in contexts)
        {
            if (!requested.Add(context))
                continue;
            OldLoadContexts.Add(new WeakReference<AssemblyLoadContext>(context));
            context.Unload();
        }
    }

    /// <summary>
    /// Wires dependencies from the assembly references of the packages in one load batch.
    /// </summary>
    private static void WireDependencies(IReadOnlyList<ModLoadContext> contexts)
    {
        var owners = new Dictionary<string, ModLoadContext>(StringComparer.OrdinalIgnoreCase);

        foreach (ModLoadContext context in contexts)
            foreach (string assemblyName in context.Assemblies.Keys)
                if (!owners.TryAdd(assemblyName, context))
                    throw new InvalidOperationException($"Assembly '{assemblyName}' is provided by more than one Mod.");

        foreach (ModLoadContext context in contexts)
        {
            foreach (AssemblyName reference in context.Assemblies.Values
                .SelectMany(assembly => assembly.GetReferencedAssemblies()))
            {
                if (reference.Name is not { } name
                    || !owners.TryGetValue(name, out ModLoadContext? dependency)
                    || ReferenceEquals(dependency, context)
                    || context.Dependencies.Contains(dependency))
                    continue;

                context.AddDependency(dependency);
                dependency.Dependents ??= [];
                dependency.Dependents.Add(context);
            }
        }
    }

    /// <summary>
    /// Returns the names of unloaded contexts that are still reachable.
    /// </summary>
    public static IEnumerable<string> GetOldLoadContexts()
    {
        foreach (var reference in OldLoadContexts)
            if (reference.TryGetTarget(out AssemblyLoadContext? context))
                yield return context.Name ?? "";
    }

    /// <summary>
    /// Returns the loaded assembly and symbol byte count of each active package.
    /// </summary>
    public static Dictionary<string, long> BytesLoaded()
    {
        return LoadedModContexts.ToDictionary(pair => pair.Key, pair => pair.Value.BytesLoaded, StringComparer.Ordinal);
    }

    /// <summary>
    /// Finds an active context or reports that the package is not loaded.
    /// </summary>
    private static ModLoadContext GetContext(string name)
    {
        return LoadedModContexts.TryGetValue(name, out ModLoadContext? context)
            ? context
            : throw new KeyNotFoundException($"Mod '{name}' is not loaded.");
    }

    /// <summary>
    /// Identifies the active package owning an assembly, excluding contexts from an older load.
    /// </summary>
    public static bool TryGetAssemblyOwner(Assembly assembly, out string name)
    {
        if (AssemblyLoadContext.GetLoadContext(assembly) is ModLoadContext context
            && LoadedModContexts.TryGetValue(context.ModFile.Name!, out ModLoadContext? current)
            && ReferenceEquals(current, context))
        {
            name = context.ModFile.Name!;
            return true;
        }

        name = "";
        return false;
    }

    /// <summary>
    /// Finds the first package-owned stack frame.
    /// </summary>
    public static bool TryGetFirstMod(StackTrace trace, out string name)
    {
        foreach (StackFrame frame in trace.GetFrames())
            if (frame.GetMethod()?.DeclaringType?.Assembly is { } assembly
                && TryGetAssemblyOwner(assembly, out name))
                return true;

        name = "";
        return false;
    }
}

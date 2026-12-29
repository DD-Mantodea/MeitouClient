using System.Reflection;
using Meitou.Game.Modding.Attributes;
using Meitou.Game.Modding.Content;
using Meitou.Game.Modding.Core;
using Meitou.Game.Modding.Interfaces;
using Meitou.Game.Modding.Systems;

namespace Meitou.Game.Modding;

/// <summary>
/// One loaded code mod and the root of its content.
/// </summary>
public class Mod
{
    internal bool Loading;

    internal ContentCache Content { get; private set; }

    internal KenshiModFile? File { get; set; }

    public Assembly? Code { get; internal set; }

    public virtual string? Name => File?.Name;

    public Version? MeitouVersion { get; internal set; }

    public virtual Version? Version => File?.Version;

    public bool ContentAutoloadingEnabled { get; init; } = true;

    public Mod()
    {
        Content = new ContentCache(this);
    }

    public bool AddContent<T>() where T : IModLoadable, new()
    {
        return AddContent(new T());
    }

    public bool AddContent(IModLoadable instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        if (!Loading)
            throw new InvalidOperationException("Content can only be added while the Mod is loading.");

        if (!instance.IsLoadingEnabled(this))
            return false;

        instance.Load(this);

        Content.Add(instance);

        ContentInstance.Register(instance);

        return true;
    }

    public IEnumerable<IModLoadable> GetContent() => Content.GetContent();

    public IEnumerable<T> GetContent<T>() where T : IModLoadable => Content.GetContent<T>();

    public IEnumerable<T> GetContent<T>(bool allMods) where T : IModLoadable =>
        allMods ? ContentCache.GetContentForAllMods<T>() : GetContent<T>();

    public virtual void Load() { }

    public virtual void PostSetupContent() { }

    public virtual void Unload() { }

    internal void SetupContent()
    {
        LoaderUtils.ForEachAndAggregateExceptions(GetContent<ModType>(), content => content.SetupContent());
    }

    internal void UnloadContent()
    {
        Unload();

        SystemLoader.OnModUnload(this);
        foreach (IModLoadable loadable in GetContent().Reverse())
            loadable.Unload();

        Content.Clear();
    }

    internal void AutoLoad()
    {
        if (Code == null)
            return;

        if (ContentAutoloadingEnabled)
        {
            IEnumerable<Type> loadableTypes = AssemblyManager.GetLoadableTypes(Code)
                .Where(type => !type.IsAbstract && !type.ContainsGenericParameters)
                .Where(type => AutoLoadAttribute.GetValue(type).NeedsAutoLoad)
                .OrderBy(type => type.FullName, StringComparer.InvariantCulture);

            LoaderUtils.ForEachAndAggregateExceptions(loadableTypes, TryAutoLoad);
        }
    }

    public void TryAutoLoad(Type type)
    {
        foreach (Type autoLoad in type.GetInterfaces()
            .Where(type => type.IsGenericType
                && type.GetGenericTypeDefinition() == typeof(IAutoLoad<>)))
        {
            AutoLoadInvokerMethod
                .MakeGenericMethod(autoLoad.GetGenericArguments())
                .Invoke(null, [this, type]);
        }
    }

    private static void AutoLoadInvoker<T>(Mod mod, Type type) where T : IAutoLoad
    {
        T.AutoLoad(mod, type);
    }

    private static readonly MethodInfo AutoLoadInvokerMethod =
        typeof(Mod).GetMethod(nameof(AutoLoadInvoker), BindingFlags.Static | BindingFlags.NonPublic)!;
}

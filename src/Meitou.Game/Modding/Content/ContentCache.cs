using System.Collections;
using Meitou.Game.Modding.Interfaces;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// Stores the content instances added to one Mod and caches typed views.
/// </summary>
internal sealed class ContentCache
{
    private static readonly Dictionary<Type, IList> CachedContentForAllMods = [];

    private readonly Mod _mod;

    private readonly List<IModLoadable> _content = [];

    private readonly Dictionary<Type, IList> _cachedContent = [];

    internal static bool ContentLoadingFinished;

    internal ContentCache(Mod mod)
    {
        _mod = mod;
    }

    internal static void Unload()
    {
        ContentLoadingFinished = false;

        CachedContentForAllMods.Clear();
    }

    internal void Add(IModLoadable loadable)
    {
        _content.Add(loadable);
    }

    public IEnumerable<IModLoadable> GetContent() => _content.AsReadOnly();

    public static IEnumerable<T> GetContentForAllMods<T>() where T : IModLoadable
    {
        if (CachedContentForAllMods.TryGetValue(typeof(T), out IList? cachedContent))
            return (IReadOnlyList<T>)cachedContent;

        IEnumerable<T> query = ModLoader.Mods.SelectMany(static mod => mod.GetContent<T>());

        if (!ContentLoadingFinished)
            return query;

        IReadOnlyList<T> content = [.. query];

        CachedContentForAllMods[typeof(T)] = (IList)content;

        return content;
    }

    public IEnumerable<T> GetContent<T>() where T : IModLoadable
    {
        if (_cachedContent.TryGetValue(typeof(T), out IList? cachedContent))
            return (IReadOnlyList<T>)cachedContent;

        if (_content.Count == 0)
            return [];

        IEnumerable<T> query = _content.OfType<T>();

        if (_mod.Loading)
            return query;

        IReadOnlyList<T> content = [.. query];

        _cachedContent[typeof(T)] = (IList)content;

        return content;
    }

    internal void Clear()
    {
        _content.Clear();

        _cachedContent.Clear();
    }
}

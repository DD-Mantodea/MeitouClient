namespace Meitou.Simulation.Modding;

/// <summary>Owns item-use handlers keyed by item record id.</summary>
public static class ItemUseLoader
{
    static readonly Dictionary<string, ItemUseHandler> Handlers = new(StringComparer.Ordinal);

    public static IReadOnlyDictionary<string, ItemUseHandler> All => Handlers;

    public static bool TryGet(string record, out ItemUseHandler? handler) => Handlers.TryGetValue(record, out handler);

    internal static void Add(string record, ItemUseHandler handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(record);
        ArgumentNullException.ThrowIfNull(handler);

        if (Handlers.TryGetValue(record, out var earlier))
        {
            Handlers[record] = use => earlier(use) || use.Inventory.All().Contains(use.Item) && handler(use);
        }
        else
        {
            Handlers.Add(record, handler);
        }
    }

    internal static void Clear() => Handlers.Clear();
}

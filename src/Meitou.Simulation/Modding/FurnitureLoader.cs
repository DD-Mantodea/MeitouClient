using Meitou.Simulation.Production;

namespace Meitou.Simulation.Modding;

/// <summary>Owns shared furniture rules by building record; later registrations replace earlier ones.</summary>
public static class FurnitureLoader
{
    static readonly Dictionary<string, FurnitureUse> Uses = new(StringComparer.Ordinal);

    public static IReadOnlyDictionary<string, FurnitureUse> All => Uses;
    public static bool Any => Uses.Count > 0;

    internal static void Add(FurnitureUse use)
    {
        ArgumentNullException.ThrowIfNull(use);
        if (use.Refusal() is { } refusal) throw new ArgumentException(refusal, nameof(use));
        Uses[use.Building] = use;
    }

    internal static void Clear() => Uses.Clear();
}

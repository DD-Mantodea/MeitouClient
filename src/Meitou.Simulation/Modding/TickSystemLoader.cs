using System.Runtime.CompilerServices;

namespace Meitou.Simulation.Modding;

/// <summary>
/// Owns the extra tick-system factories registered through content types. Worlds ask this loader directly instead of
/// receiving an extension table.
/// </summary>
public static class TickSystemLoader
{
    static readonly List<SystemFactory> Factories = [];
    static readonly ConditionalWeakTable<ITickSystem, SystemFactory> MadeBy = new();

    public static IReadOnlyList<SystemFactory> All => Factories;
    public static bool Any => Factories.Count > 0;

    internal static void Add(SystemFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (string.IsNullOrWhiteSpace(factory.Owner)) throw new ArgumentException("A tick system needs an owner.", nameof(factory));
        if (string.IsNullOrWhiteSpace(factory.Name)) throw new ArgumentException("A tick system needs a name.", nameof(factory));
        Factories.Add(factory);
    }

    public static SystemFactory? FactoryOf(ITickSystem system) => MadeBy.TryGetValue(system, out var factory) ? factory : null;

    internal static void Made(ITickSystem system, SystemFactory factory) => MadeBy.AddOrUpdate(system, factory);

    internal static void TellOutdated(ITickSystem system, Exception e)
    {
        if (FactoryOf(system) is { } factory) Content.CodeModFaults.Tell(factory.Owner, e);
    }

    internal static void Clear() => Factories.Clear();
}

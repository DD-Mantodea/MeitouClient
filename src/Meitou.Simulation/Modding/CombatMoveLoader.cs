namespace Meitou.Simulation.Modding;

/// <summary>A combat move source together with the mod that owns it.</summary>
public sealed record CombatMoveRegistration(string Owner, CombatMoveSource Source);

/// <summary>Owns combat move sources in registration order; the first source that answers wins.</summary>
public static class CombatMoveLoader
{
    static readonly List<CombatMoveRegistration> Sources = [];

    public static IReadOnlyList<CombatMoveRegistration> All => Sources;
    public static bool Any => Sources.Count > 0;

    internal static void Add(string owner, CombatMoveSource source)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentNullException.ThrowIfNull(source);
        Sources.Add(new CombatMoveRegistration(owner, source));
    }

    internal static void Clear() => Sources.Clear();
}

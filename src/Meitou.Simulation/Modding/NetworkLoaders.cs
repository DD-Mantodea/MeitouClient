using Meitou.Simulation.Network;

namespace Meitou.Simulation.Modding;

/// <summary>Owns mod command codecs. Transport objects read this loader's registry directly.</summary>
public static class CommandLoader
{
    static readonly ModCommands Registry = new();

    public static ModCommands Commands => Registry;
    public static int Count => Registry.Count;

    internal static void Add(ModCommandType entry) => Registry.Add(entry);
    internal static void Clear() => Registry.Clear();
}

/// <summary>Owns snapshot-extra codecs. World publishing and replicas read this loader's registry directly.</summary>
public static class SnapshotExtraLoader
{
    static readonly ModSnapshotExtras Registry = new();

    public static ModSnapshotExtras Extras => Registry;
    public static int Count => Registry.Count;

    internal static void Add(ModExtraType entry) => Registry.Add(entry);
    internal static void Clear() => Registry.Clear();
}

using Meitou.Simulation.Modding;
using Meitou.Simulation.Network;

namespace Meitou.Game.Modding.Content;

/// <summary>A snapshot-extra codec published to SnapshotExtraLoader.</summary>
public abstract class ModSnapshotExtra : ModType
{
    public abstract ModExtraType CreateEntry(string owner);

    protected sealed override void Register()
    {
        ModTypeLookup<ModSnapshotExtra>.Register(this);
        SnapshotExtraLoader.Add(CreateEntry(Mod?.Name ?? "Mod"));
    }
}

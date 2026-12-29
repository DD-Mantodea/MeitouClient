using Meitou.Simulation.Modding;
using Meitou.Simulation.Network;

namespace Meitou.Game.Modding.Content;

/// <summary>A networked command codec published to CommandLoader.</summary>
public abstract class ModCommand : ModType
{
    public abstract ModCommandType CreateEntry(string owner);

    protected sealed override void Register()
    {
        ModTypeLookup<ModCommand>.Register(this);
        CommandLoader.Add(CreateEntry(Mod?.Name ?? "Mod"));
    }
}

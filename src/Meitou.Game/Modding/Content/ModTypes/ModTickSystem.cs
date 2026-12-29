using Meitou.Simulation;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// A simulation tick system created fresh for every world and spliced at <see cref="Anchor"/>. Content loading,
/// registration and ownership are handled by <see cref="TickSystemLoader"/>.
/// </summary>
public abstract class ModTickSystem : ModType
{
    public virtual SystemAnchor Anchor => SystemAnchor.End;

    protected abstract ITickSystem CreateSystem(SystemBuildContext context);

    protected sealed override void Register()
    {
        ModTypeLookup<ModTickSystem>.Register(this);
        string owner = Mod?.Name ?? "Mod";
        TickSystemLoader.Add(new SystemFactory(owner, Name, Anchor, context => CreateSystem(context)));
    }
}

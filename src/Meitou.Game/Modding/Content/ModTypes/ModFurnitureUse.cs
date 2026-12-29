using Meitou.Simulation.Modding;
using Meitou.Simulation.Production;

namespace Meitou.Game.Modding.Content;

/// <summary>A shared furniture rule published to FurnitureLoader by building record id.</summary>
public abstract class ModFurnitureUse : ModType
{
    public abstract FurnitureUse Furniture { get; }

    protected sealed override void Register()
    {
        ModTypeLookup<ModFurnitureUse>.Register(this);
        FurnitureLoader.Add(Furniture);
    }
}

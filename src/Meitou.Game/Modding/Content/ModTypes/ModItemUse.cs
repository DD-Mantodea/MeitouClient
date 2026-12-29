using Meitou.Simulation;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding.Content;

/// <summary>Handles right-click use of one or more item record ids; ItemUseLoader chains handlers in load order.</summary>
public abstract class ModItemUse : ModType
{
    public abstract string ItemRecord { get; }

    protected abstract bool Use(ItemUse use);

    protected sealed override void Register()
    {
        ModTypeLookup<ModItemUse>.Register(this);
        ItemUseLoader.Add(ItemRecord, Use);
    }
}

using Meitou.Simulation;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding.Content;

/// <summary>A source of display-only combat moves, owned and ordered by CombatMoveLoader.</summary>
public abstract class ModCombatMove : ModType
{
    protected abstract CombatMove? TryMove(World world, CharacterId id, long tick);

    protected sealed override void Register()
    {
        ModTypeLookup<ModCombatMove>.Register(this);
        CombatMoveLoader.Add(Mod?.Name ?? "Mod", TryMove);
    }
}

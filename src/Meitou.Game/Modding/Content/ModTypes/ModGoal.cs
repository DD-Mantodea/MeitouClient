using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding.Content;

/// <summary>A goal type claim; TaskType is assigned by GoalLoader.</summary>
public abstract class ModGoal : ModType
{
    public TaskType Type { get; private set; }
    public abstract string GoalName { get; }

    protected sealed override void Register()
    {
        ModTypeLookup<ModGoal>.Register(this);
        Type = GoalLoader.Add(Mod?.Name ?? "Mod", GoalName);
    }
}

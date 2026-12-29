using Meitou.Simulation;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding.Content;

/// <summary>A dialogue condition. Its numeric <see cref="Code"/> is assigned by DialogueConditionLoader.</summary>
public abstract class ModDialogueCondition : ModType
{
    public int Code { get; private set; }

    protected abstract bool Check(DialogueCheck check);

    protected sealed override void Register()
    {
        ModTypeLookup<ModDialogueCondition>.Register(this);
        Code = DialogueConditionLoader.Add(Mod?.Name ?? "Mod", Check);
    }
}

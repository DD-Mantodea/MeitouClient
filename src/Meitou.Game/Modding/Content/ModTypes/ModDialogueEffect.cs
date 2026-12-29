using Meitou.Simulation;
using Meitou.Simulation.Modding;

namespace Meitou.Game.Modding.Content;

/// <summary>A dialogue effect. Its numeric <see cref="Code"/> is assigned by DialogueEffectLoader.</summary>
public abstract class ModDialogueEffect : ModType
{
    public int Code { get; private set; }

    protected abstract void Apply(DialogueAct act);

    protected sealed override void Register()
    {
        ModTypeLookup<ModDialogueEffect>.Register(this);
        Code = DialogueEffectLoader.Add(Mod?.Name ?? "Mod", Apply);
    }
}

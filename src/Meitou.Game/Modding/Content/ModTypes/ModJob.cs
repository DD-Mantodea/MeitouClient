using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Modding;
using Meitou.Simulation.Production;

namespace Meitou.Game.Modding.Content;

/// <summary>A mod job type; TaskType is assigned by JobLoader and can be used while creating building offers.</summary>
public abstract class ModJob : ModType
{
    public TaskType Type { get; private set; }
    public abstract string JobName { get; }

    protected virtual IReadOnlyList<ModJobOffer> CreateOffers() => [];

    protected sealed override void Register()
    {
        ModTypeLookup<ModJob>.Register(this);
        string owner = Mod?.Name ?? "Mod";
        Type = JobLoader.Reserve(owner, JobName);
        try
        {
            JobLoader.AddOffers(Type, CreateOffers());
        }
        catch
        {
            JobLoader.Remove(Type, owner);
            throw;
        }
    }
}

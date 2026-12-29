using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Production;

namespace Meitou.Simulation.Modding;

/// <summary>Owns mod job names and building offers; task ids are reserved through TaskTypeLoader.</summary>
public static class JobLoader
{
    static readonly Dictionary<TaskType, string> Names = [];
    static readonly List<ModJobOffer> Offers = [];

    public static IReadOnlyDictionary<TaskType, string> NamesByType => Names;
    public static IReadOnlyList<ModJobOffer> AllOffers => Offers;
    public static string? NameOf(TaskType type) => Names.GetValueOrDefault(type);

    internal static TaskType Reserve(string owner, string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        TaskType type = TaskTypeLoader.Reserve(owner);
        try
        {
            Names.Add(type, displayName);
            return type;
        }
        catch
        {
            Names.Remove(type);
            TaskTypeLoader.Release(type, owner);
            throw;
        }
    }

    internal static void AddOffers(TaskType type, IReadOnlyList<ModJobOffer> offers)
    {
        if (!Names.ContainsKey(type)) throw new ArgumentException("The job type is not registered.", nameof(type));
        if (offers.Count > 1) throw new InvalidOperationException("A job type may register one building offer.");
        foreach (var offer in offers)
        {
            if (offer.Type != type) throw new ArgumentException("A job offer's type must be its job's assigned type.", nameof(offers));
            if (offer.Refusal() is { } refusal) throw new ArgumentException(refusal, nameof(offers));
        }
        Offers.AddRange(offers);
    }

    internal static void Remove(TaskType type, string owner)
    {
        Names.Remove(type);
        Offers.RemoveAll(offer => offer.Type == type);
        TaskTypeLoader.Release(type, owner);
    }

    internal static void Clear()
    {
        Names.Clear();
        Offers.Clear();
    }
}

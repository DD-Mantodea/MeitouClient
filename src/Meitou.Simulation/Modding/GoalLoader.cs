using Meitou.Data.Gameplay.Ai;

namespace Meitou.Simulation.Modding;

/// <summary>A goal type claimed by a mod: the mod id and the name shown in logs.</summary>
public sealed record ModGoalType(string Owner, string Name);

/// <summary>Owns mod goal type claims; task ids are reserved through TaskTypeLoader.</summary>
public static class GoalLoader
{
    static readonly Dictionary<TaskType, ModGoalType> Claims = [];

    public static IReadOnlyDictionary<TaskType, ModGoalType> All => Claims;

    public static ModGoalType? ClaimOf(TaskType type) => Claims.GetValueOrDefault(type);

    internal static TaskType Add(string owner, string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        TaskType type = TaskTypeLoader.Reserve(owner);
        Claims.Add(type, new ModGoalType(owner, displayName));
        return type;
    }

    internal static void Clear() => Claims.Clear();
}

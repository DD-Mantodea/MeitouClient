using Meitou.Data.Gameplay.Ai;

namespace Meitou.Simulation.Modding;

/// <summary>Assigns mod task ids and records their owning mod across jobs and goals.</summary>
public static class TaskTypeLoader
{
    static readonly Dictionary<TaskType, string> Owners = [];
    static int s_next = ModCode.FirstAssignable;

    public static IReadOnlyDictionary<TaskType, string> All => Owners;
    public static string? OwnerOf(TaskType type) => Owners.GetValueOrDefault(type);

    internal static TaskType Reserve(string owner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        var type = (TaskType)s_next++;
        Owners.Add(type, owner);
        return type;
    }

    internal static void Release(TaskType type, string owner)
    {
        if (Owners.TryGetValue(type, out var registered) && registered == owner)
        {
            Owners.Remove(type);
            if ((int)type == s_next - 1) s_next--;
        }
    }

    internal static void Clear()
    {
        Owners.Clear();
        s_next = ModCode.FirstAssignable;
    }
}

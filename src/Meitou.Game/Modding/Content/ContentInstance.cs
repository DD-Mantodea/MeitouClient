using System.Collections.Concurrent;
using Meitou.Game.Modding.Core;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// Registers content objects by their runtime type and clears them with the mod generation.
/// </summary>
public static class ContentInstance
{
    private static readonly ConcurrentDictionary<Type, ConcurrentBag<object>> Instances = new();

    static ContentInstance()
    {
        TypeCaching.OnClear += Clear;
    }

    public static void Register(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        Instances.GetOrAdd(instance.GetType(), static _ => []).Add(instance);
    }

    private static void Clear()
    {
        Instances.Clear();
    }
}

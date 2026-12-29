using Meitou.Game.Modding.Core;
using Meitou.Game.Modding.Interfaces;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// Enables content instances to be retrieved by name.
/// </summary>
public static class ModTypeLookup<T> where T : IModType
{
    private static readonly Dictionary<string, T> ByFullName = [];

    private static readonly Dictionary<string, Dictionary<string, T>> ByMod = [];

    static ModTypeLookup()
    {
        TypeCaching.OnClear += Clear;
    }

    public static void Register(T instance)
    {
        string modName = instance.Mod?.Name ?? "Meitou";

        if (ByFullName.ContainsKey(instance.FullName))
            throw new InvalidOperationException($"An instance named '{instance.FullName}' is already registered.");

        ByFullName[instance.FullName] = instance;

        if (!ByMod.TryGetValue(modName, out Dictionary<string, T>? byName))
            ByMod[modName] = byName = [];

        byName[instance.Name] = instance;
    }

    public static bool TryGet(string fullName, out T? value) => ByFullName.TryGetValue(fullName, out value);

    public static bool TryGet(string modName, string name, out T? value)
    {
        if (!ByMod.TryGetValue(modName, out Dictionary<string, T>? byName))
        {
            value = default;
            return false;
        }

        return byName.TryGetValue(name, out value);
    }

    private static void Clear()
    {
        ByFullName.Clear();
        ByMod.Clear();
    }
}

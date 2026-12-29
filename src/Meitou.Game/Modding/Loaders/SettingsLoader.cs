using Meitou.Game.Modding.Content;
using Meitou.Game.Runtime;

namespace Meitou.Game.Modding.Loaders;

/// <summary>Owns the generation's registered runtime settings groups.</summary>
public static class SettingsLoader
{
    private static readonly SettingsContentLoader Content = new();

    public static IReadOnlyList<ModSettingsGroup> Groups => Content.Items;

    internal static void Add(ModSettingsGroup group) => Content.Register(group);

    internal static void Unload() => Content.Unload();
}

internal sealed class SettingsContentLoader : Loader
{
    private readonly List<ModSettingsGroup> _items = [];

    public IReadOnlyList<ModSettingsGroup> Items => _items;

    public void Register(ModSettingsGroup item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Reserve();
        _items.Add(item);
    }

    internal override void Unload()
    {
        base.Unload();
        _items.Clear();
    }
}

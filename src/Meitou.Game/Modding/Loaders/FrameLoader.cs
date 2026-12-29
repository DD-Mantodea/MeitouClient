using Meitou.Game.Modding.Content;

namespace Meitou.Game.Modding.Loaders;

/// <summary>Owns the generation's registered <see cref="ModFrameHook"/> instances.</summary>
public static class FrameLoader
{
    private static readonly FrameContentLoader Content = new();

    public static IReadOnlyList<ModFrameHook> Hooks => Content.Items;

    internal static void Add(ModFrameHook hook) => Content.Register(hook);

    internal static void Unload() => Content.Unload();
}

internal sealed class FrameContentLoader : Loader<ModFrameHook> { }

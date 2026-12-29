namespace Meitou.Game.Modding.Core;

/// <summary>
/// Clears process-wide caches when all code mods are unloaded.
/// </summary>
internal static class TypeCaching
{
    /// <summary>
    /// Raised before the next code-mod generation is loaded.
    /// </summary>
    internal static event Action? OnClear;

    /// <summary>
    /// Clears every cache registered with this generation.
    /// </summary>
    internal static void Clear() => OnClear?.Invoke();
}

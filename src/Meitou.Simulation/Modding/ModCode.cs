namespace Meitou.Simulation.Modding;

/// <summary>
/// Numeric ranges reserved for content loaded from mods. Vanilla records stay below <see cref="FirstModCode"/>;
/// loaders allocate assignable ids above the built-in compatibility range.
/// </summary>
public static class ModCode
{
    public const int FirstModCode = 1000;
    internal const int FirstAssignable = 1010;
}

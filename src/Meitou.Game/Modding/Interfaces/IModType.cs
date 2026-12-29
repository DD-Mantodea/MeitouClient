namespace Meitou.Game.Modding.Interfaces;

/// <summary>
/// A named content instance that can be looked up through <c>ModTypeLookup&lt;T&gt;</c>.
/// </summary>
public interface IModType
{
    string Name { get; }

    string FullName { get; }

    Mod Mod { get; }
}

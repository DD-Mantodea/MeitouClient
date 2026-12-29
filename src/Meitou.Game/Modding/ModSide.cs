namespace Meitou.Game.Modding;

/// <summary>
/// The runtime side a code mod or an automatically loaded type applies to.
/// </summary>
public enum ModSide
{
    Both,
    Client,
    Server,
    NoSync,
}

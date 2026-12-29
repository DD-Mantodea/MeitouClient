using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Meitou.Tests")]
[assembly: InternalsVisibleTo("meitou-viewer")]
[assembly: InternalsVisibleTo("meitou-metal-host")]
[assembly: InternalsVisibleTo("meitou-tools")]
// Build mode and the headless simulation share wall placement. Preserve the existing public names for compiled mods.
[assembly: TypeForwardedTo(typeof(Meitou.Game.Building.WallLine))]
[assembly: TypeForwardedTo(typeof(Meitou.Game.Building.WallPiece))]
[assembly: TypeForwardedTo(typeof(Meitou.Game.Building.WallSnap))]
[assembly: TypeForwardedTo(typeof(Meitou.Game.Building.WallLink))]

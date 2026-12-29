using System.Numerics;
using Meitou.Simulation;

namespace Meitou.Game.Runtime;

/// <summary>Context handed to a runtime debug-menu command.</summary>
internal sealed record DebugCommandContext(
    string Field, IReadOnlyList<CharacterId> Selected, Vector3 Target, long Tick, Action<SimCommand> Enqueue);

/// <summary>Context handed to a runtime developer-console command.</summary>
internal sealed record ConsoleCommandContext(
    IReadOnlyList<string> Arguments, IReadOnlyList<CharacterId> Selected, Vector3 Target, WorldSnapshot Snapshot, long Tick,
    Action<SimCommand> Enqueue);

/// <summary>A developer-console command contributed by runtime content.</summary>
internal sealed record ModConsoleCommand(string Owner, string Name, string Usage, string Help, Func<ConsoleCommandContext, string> Run);

/// <summary>A debug-menu row contributed by runtime content.</summary>
internal sealed record ModDebugCommand(string Owner, string Label, bool HasField, Func<DebugCommandContext, string> Run);

/// <summary>A per-frame callback owned by runtime content; disabled after its first exception.</summary>
internal sealed class ModFrameView(string owner, Action<ModFrame> run)
{
    public string Owner => owner;
    public Action<ModFrame> Run => run;
    public bool Faulted { get; set; }
}

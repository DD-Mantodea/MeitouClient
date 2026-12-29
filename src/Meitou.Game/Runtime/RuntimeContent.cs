using Meitou.Data.Gameplay.Construction;
using Meitou.Game.Host.Input;
using Meitou.Game.Rendering.Post;
using Meitou.Simulation;

namespace Meitou.Game.Runtime;

/// <summary>
/// Runtime-owned registries and state for one mod generation. This type contains no code loading, reflection,
/// manifest parsing, or registration context; content loaders publish their initialized objects here.
/// </summary>
internal sealed class RuntimeContent
{
    public ModAudioModulations AudioModulations { get; } = new();
    public ModEffects Effects { get; } = new();
    public ModMeshHost Meshes { get; } = new();
    public ModStreamHost Streams { get; } = new();
    public ModNavigationHost Navigation { get; } = new();
    public ModTerrainHost Terrain { get; } = new();
    public ModObjects Objects { get; } = new();
    public ModGlows Glows { get; } = new();
    public ModOutlines Outlines { get; } = new();
    public ModPostPasses PostPasses { get; } = new();
    public ModBuildingEvents BuildingEvents { get; } = new();
    public ModPoseModifiers PoseModifiers { get; } = new();
    public ModCameraModifiers CameraModifiers { get; } = new();
    public ModTelemetryRegistry Telemetry { get; } = new();
    public ModShotSounds ShotSounds { get; } = new();
    public ModStatsExtensions StatsContent { get; } = new();
    public GraphicsOverrides Graphics { get; } = new();
    public ModTrails Trails { get; } = new();
    public ModDecals Decals { get; } = new();
    public ModTracers Tracers { get; } = new();
    public ModInterfaceHub Interface { get; } = new();

    internal ModHiddenHolds HiddenHolds => Interface.Hidden;
    internal void DropOldHolds() => Interface.DropOldHolds();

    public List<ModDebugCommand> DebugCommands { get; } = [];
    public List<ModConsoleCommand> ConsoleCommands { get; } = [];
    public List<ModKeyAction> KeyActions { get; } = [];
    public List<ModFrameView> Frames { get; } = [];
    public List<ModPlacementRule> PlacementRules { get; } = [];
    public List<ModSettingsGroup> Settings { get; } = [];

    public bool HasPlacementRules => PlacementRules.Count > 0;

    public bool WaivePlacement(PlacementAsk ask, PlacementFailure failure)
    {
        foreach (var rule in PlacementRules)
        {
            if (rule.Faulted || rule.Rule.Waive is not { } waive) continue;

            try
            {
                if (waive(ask, failure)) return true;
            }
            catch (Exception e)
            {
                Fault(rule, e);
            }
        }
        return false;
    }

    public string? RefusePlacement(PlacementAsk ask)
    {
        foreach (var rule in PlacementRules)
        {
            if (rule.Faulted || rule.Rule.Refuse is not { } refuse) continue;

            try
            {
                if (refuse(ask) is { } text) return text;
            }
            catch (Exception e)
            {
                Fault(rule, e);
            }
        }
        return null;
    }

    static void Fault(ModPlacementRule rule, Exception e)
    {
        rule.Faulted = true;
        Console.Error.WriteLine($"mod       {rule.Owner}: placement rule disabled: {e.GetType().Name}: {e.Message}");
        Content.CodeModFaults.Tell(rule.Owner, e);
    }
}

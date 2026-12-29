using System.Numerics;
using Meitou.Game.Rendering.Frame;
using Meitou.Lua;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace Meitou.Game.Runtime;

/// <summary>
/// Stateless conversions from host snapshots to the read-only values exposed by the built-in Lua bridge.
/// The Lua mod loader is not part of the code-mod runtime; these helpers remain for the Lua bridge and its tests.
/// </summary>
internal static class LuaProjection
{
    internal static LuaCameraSnap CaptureCamera(WorldCamera cam, int width, int height)
    {
        Vector3 eye = cam.Eye;
        Vector3 forward = cam.Target - eye;
        float length = forward.Length();
        forward = length > 1e-5f ? forward / length : new Vector3(0, 0, -1);

        double yaw = ((Math.Atan2(forward.X, forward.Z) * 180.0 / Math.PI) + 360.0) % 360.0;
        double pitch = Math.Asin(Math.Clamp((double)forward.Y, -1.0, 1.0)) * 180.0 / Math.PI;
        double fov = float.IsFinite(cam.FieldOfView) && cam.FieldOfView > 0.05f
            ? cam.FieldOfView * 180.0 / Math.PI
            : Data.World.KenshiCamera.FieldOfView * 180.0 / Math.PI;
        double aspect = width > 0 && height > 0 ? (double)width / height : 16.0 / 9.0;

        return new LuaCameraSnap(eye.X, eye.Y, eye.Z, forward.X, forward.Y, forward.Z, yaw, pitch, fov, aspect) { Roll = cam.Roll };
    }

    internal static LuaGameEvent BuildCombatHitEvent(World? world, in CombatHit hit)
    {
        double cut = hit.Damage.Cut;
        double blunt = hit.Damage.Blunt;
        double pierce = hit.Damage.Pierce;
        Dictionary<string, object?> payload = new(20)
        {
            ["tick"] = hit.Tick,
            ["source"] = hit.Source.ToString().ToLowerInvariant(),
            ["attackerSlot"] = hit.Attacker.Slot,
            ["attackerGen"] = hit.Attacker.Generation,
            ["attackerName"] = CharacterName(world, hit.Attacker),
            ["victimSlot"] = hit.Victim.Slot,
            ["victimGen"] = hit.Victim.Generation,
            ["victimName"] = CharacterName(world, hit.Victim),
            ["part"] = hit.Part,
            ["partName"] = PartName(world, hit.Victim, hit.Part),
            ["cut"] = cut,
            ["blunt"] = blunt,
            ["pierce"] = pierce,
            ["stun"] = (double)hit.Damage.ExtraStun,
            ["damage"] = cut + blunt + pierce,
            ["x"] = (double)hit.VictimPosition.X,
            ["y"] = (double)hit.VictimPosition.Y,
            ["z"] = (double)hit.VictimPosition.Z,
            ["intended"] = hit.Intended,
            ["lowStrike"] = hit.LowStrike,
        };
        return new LuaGameEvent("hit", payload);
    }

    static string CharacterName(World? world, CharacterId id) =>
        world is null || id.IsNone || !world.Characters.TryResolveNext(id, out int slot)
            ? ""
            : world.Characters.Cold(slot)?.Name ?? "";

    static string PartName(World? world, CharacterId victim, int partIndex)
    {
        if (world is null || victim.IsNone || partIndex < 0 || !world.Characters.TryResolveNext(victim, out int slot)) return "";
        var parts = world.Characters.Cold(slot)?.Medical?.Parts;
        return parts is null || partIndex >= parts.Count ? "" : parts[partIndex].Template?.StringId ?? "";
    }
}

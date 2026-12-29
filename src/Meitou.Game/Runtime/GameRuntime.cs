using System.Numerics;
using Meitou.Content;
using Meitou.Game.DevTools;
using Meitou.Game.Effects;
using Meitou.Game.Host;
using Meitou.Game.Host.Input;
using Meitou.Game.Modding.Loaders;
using Meitou.Game.Modding.Systems;
using Meitou.Game.Rendering.Characters;
using Meitou.Simulation;
using Meitou.Simulation.Session;

namespace Meitou.Game.Runtime;

/// <summary>
/// Per-session runtime services consumed by the game host. Code loading belongs to <see cref="Modding.ModLoader"/>;
/// this type only stores and drives the runtime models those loaders publish.
/// </summary>
internal sealed class GameRuntime(GameHost host)
{
    readonly GameHost _host = host;
    internal RuntimeContent Mods { get; } = new();

    ModFrame? _frame;
    ModEffectPlayer? _effectPlayer;
    long _effectsFor;
    (long Epoch, double Seconds) _glowsFor;
    readonly List<(GlowTarget Target, GlowNow Glow)> _frameGlows = [];
    long _trailsFor;
    long _decalsFor = -1;
    long _tracersFor = -1;
    long _settingsChangedAt;

    const double SettingsWriteSeconds = 2;

    /// <summary>All runtime content belonging to the current generation.</summary>
    internal RuntimeContent Content => Mods;

    internal IReadOnlyList<ModKeyAction> KeyActions => Mods.KeyActions;

    internal IReadOnlyList<ModDebugCommand> ModDebugRows => Mods.DebugCommands;
    internal IReadOnlyList<ModConsoleCommand> ModConsoleCommands => Mods.ConsoleCommands;

    internal int DebugRowCount => DebugMenu.DebugLabels.Length + ModDebugRows.Count;

    internal IReadOnlyList<ModSettingsGroup> SettingsGroups() => Mods.Settings;

    /// <summary>
    /// Publishes content registered by the current <see cref="Modding.ModLoader"/> generation into the runtime
    /// registries. This is the one-way boundary from content ownership to runtime state; no mod context is exposed.
    /// </summary>
    internal void AttachLoadedContent()
    {
        Mods.Settings.Clear();
        Mods.Frames.Clear();

        foreach (ModSettingsGroup group in SettingsLoader.Groups)
            Mods.Settings.Add(group);

        foreach (var hook in FrameLoader.Hooks)
        {
            var captured = hook;
            string owner = hook.Mod?.Name ?? hook.FullName;
            Mods.Frames.Add(new ModFrameView(owner, frame => captured.UpdateFrame(frame)));
        }
    }

    List<(string Name, string Folder)>? _modFolders;

    internal IReadOnlyList<(string Name, string Folder)> EnabledModFolders()
    {
        if (_modFolders is not null) return _modFolders;

        _modFolders = [];
        try
        {
            var onDisk = Meitou.Content.ModList.Discover(_host.Install).ToDictionary(m => m.Name, StringComparer.Ordinal);
            foreach (string name in Meitou.Content.ModList.ReadEnabled(_host.Install))
            {
                if (onDisk.GetValueOrDefault(name) is { IsServerOnly: false } mod) _modFolders.Add((mod.Name, mod.Folder));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
        return _modFolders;
    }

    internal void StartWarmup() => JitWarmup.Start();

    internal void ConnectModUi(PlayerInterface ui)
    {
        Mods.Interface.Attach(new Game.Ui.PlayerModInterface(ui));
        if (!Mods.Objects.IsEmpty) ui.ModObjects = Mods.Objects;
        if (Mods.StatsContent.Any) ui.ModStats = Mods.StatsContent;
    }

    internal void FlushLuaSettings()
    {
    }

    internal void ApplyGraphicsOverrides() => Mods.Graphics.Apply();
    internal void RestoreGraphicsOverrides() => Mods.Graphics.Restore();

    internal void AppendModOutlines(List<(string Key, float Floor, Vector4 Colour)> into) => Mods.Outlines.AppendTo(into);

    internal void UpdateModsFrame()
    {
        UpdateModFrames();
        UpdateModProjectiles();
        UpdateModBuildingEvents();
        UpdateModEffects();
        UpdateModTrails();
        UpdateModDecals();
        UpdateModTracers();
        UpdateModGlows();
        WriteModSettings();
        UpdateModFaults();
    }

    internal void UpdateModsEditorFrame()
    {
        UpdateModFrames();
        _host.Gpu?.DebrisPieces.Clear();
        WriteModSettings();
        UpdateModFaults();
    }

    void UpdateModFrames()
    {
        if (_host.Player is null || _host.Player.TitleOpen) return;

        var meshes = Mods.Meshes;
        meshes.Host ??= _host;
        _host.Player.Formations.Draw(meshes);
        Mods.Outlines.BeginFrame();
        if (Mods.Frames.Count > 0)
        {
            Mods.Navigation.Nav ??= () => _host.Nav;
            if (_host.Session is WorldSession local) local.World.NavShapes = Mods.Navigation;
            _host.Characters.Motions.Clear();
            (_frame ??= new ModFrame(_host)).Advance();
            foreach (var view in Mods.Frames)
            {
                if (view.Faulted) continue;
                _frame.CurrentMod = view.Owner;
                try
                {
                    view.Run(_frame);
                }
                catch (Exception e)
                {
                    view.Faulted = true;
                    _frame.ReleaseAll(view.Owner);
                    Mods.Graphics.Drop(view.Owner);
                    Console.Error.WriteLine($"mod       {view.Owner}: frame callback disabled: {e.GetType().Name}: {e.Message}");
                    CodeModFaults.Tell(view.Owner, e);
                }
                finally
                {
                    _frame.CurrentMod = null;
                }
            }
        }
        meshes.EndFrame();
    }

    void UpdateModProjectiles()
    {
    }

    void UpdateModBuildingEvents()
    {
    }

    void UpdateModEffects()
    {
        var effects = Mods.Effects;
        _effectPlayer ??= new ModEffectPlayer(_host);
        effects.Resolve ??= _effectPlayer.Resolve;
        effects.Exists ??= _effectPlayer.Exists;
        effects.Locate ??= _effectPlayer.Place;
        long epoch = _host.Session?.Epoch ?? 0;
        if (_effectsFor != epoch)
        {
            _effectsFor = epoch;
            effects.Clear();
        }
        if (!effects.Idle) _effectPlayer.Advance(effects);
    }

    void UpdateModTrails()
    {
        var trails = Mods.Trails;
        long epoch = _host.Session?.Epoch ?? 0;
        if (_trailsFor != epoch)
        {
            _trailsFor = epoch;
            trails.Clear();
        }
        if (_host.Gpu?.Particles is not { } particles) return;

        _effectPlayer ??= new ModEffectPlayer(_host);
        if (trails.Count > 0 || particles.Ribbons.Count > 0) trails.Advance(particles.LastStep, _effectPlayer, particles.Ribbons);
    }

    void UpdateModDecals()
    {
        var decals = Mods.Decals;
        long epoch = _host.Session?.Epoch ?? 0;
        if (_decalsFor != epoch)
        {
            _decalsFor = epoch;
            decals.Clear();
        }
        if (decals.Count == 0) return;

        if (_host.BloodDecals?.DecalStore is { } store) decals.Drain(store);
        else decals.Clear();
    }

    void UpdateModTracers()
    {
        var tracers = Mods.Tracers;
        long epoch = _host.Session?.Epoch ?? 0;
        if (_tracersFor != epoch)
        {
            _tracersFor = epoch;
            tracers.Clear();
        }
        if (tracers.Count == 0) return;

        if (_host.Gpu?.Particles is { } particles) tracers.Drain(particles.Tracers);
        else tracers.Clear();
    }

    void UpdateModGlows()
    {
        var glows = Mods.Glows;
        long epoch = _host.Session?.Epoch ?? 0;
        double now = _host.Session?.ShownGameSeconds ?? 0;
        if (_glowsFor.Epoch != epoch)
        {
            _glowsFor = (epoch, now);
            glows.Clear();
            CharacterSurfaceHooks.ClearValues();
        }
        glows.Advance((float)Math.Clamp(now - _glowsFor.Seconds, 0, 1));
        _glowsFor.Seconds = now;
        ShowGlows(glows);
        ShowSurfaceValues();
    }

    void ShowGlows(ModGlows glows)
    {
        if (_host.Gpu?.Characters is not { } crowd) return;

        crowd.Glows.Clear();
        _host.Gpu.ThroughKeys.Clear();
        if (glows.Count == 0) return;

        glows.Current(_frameGlows);
        foreach (var (target, glow) in _frameGlows)
        {
            long key = _host.Characters.DrawKey(target.On);
            crowd.SetGlow(key, target, glow.Colour, glow.Strength, glow.Mode);
            if (glow.ThroughWalls) _host.Gpu.ThroughKeys.Add((key, new Vector4(glow.Colour, Math.Clamp(glow.Strength, 0, 1))));
        }
    }

    void ShowSurfaceValues()
    {
        if (_host.Gpu?.Characters is not { } crowd) return;

        crowd.SurfaceValues.Clear();
        foreach (var (key, value) in CharacterSurfaceHooks.Values)
        {
            long draw = _host.Characters.DrawKey(key.Character);
            if (!crowd.SurfaceValues.TryGetValue(draw, out var values)) crowd.SurfaceValues[draw] = values = [];
            values[(key.Hook, key.Slot)] = value;
        }
    }

    void NoteSettingsChanged() => Volatile.Write(ref _settingsChangedAt, System.Diagnostics.Stopwatch.GetTimestamp());

    void WriteModSettings()
    {
        long changed = Volatile.Read(ref _settingsChangedAt);
        if (changed == 0 || System.Diagnostics.Stopwatch.GetElapsedTime(changed).TotalSeconds < SettingsWriteSeconds) return;

        Interlocked.CompareExchange(ref _settingsChangedAt, 0, changed);
        if (!_host.GameOptions.StopWithHost) _host.Config.Save();
    }

    void UpdateModFaults()
    {
        while (CodeModFaults.TryTakeNotice(out var outdated)) Notice(outdated);
        if (_host.Session is not { } session) return;

        while (session.Events.TryTakeModFaultNotice(out var notice)) Notice(notice);
    }

    void Notice(string line)
    {
        Console.WriteLine($"mods      {line}");
        _host.Player?.Notice(line, true);
    }

    internal void PressKeyActions(ActionState actions)
    {
        var keyActions = KeyActions;
        if (keyActions.Count == 0) return;

        bool playing = _host.Player is { TitleOpen: false } && !_host.Transitions.Covered;
        ModKeyContext? context = null;
        foreach (var action in keyActions)
        {
            action.Held = playing && actions.Held(action.Action);
            if (!playing || !actions.Pressed(action.Action)) continue;

            context ??= KeyContext();
            bool wasFaulted = action.Faulted;
            if (context.Frame is { } frame) frame.CurrentMod = action.Owner;
            try
            {
                action.Press(context);
            }
            finally
            {
                if (context.Frame is { } done) done.CurrentMod = null;
            }
            if (!wasFaulted && action.Faulted)
            {
                context.Frame?.ReleaseAll(action.Owner);
                Mods.Graphics.Drop(action.Owner);
            }
        }
    }

    ModKeyContext KeyContext()
    {
        var input = _host.Session.Input;
        bool Held(Key left, Key right) => input.IsHeld(left) || input.IsHeld(right);

        return new ModKeyContext(_host.Session.CurrentSnapshot, _host.Player.SelectedIds(), _host.Session.CommandTick,
            _host.Session.Enqueue)
        {
            Frame = _frame ??= new ModFrame(_host),
            Ctrl = Held(Key.LeftControl, Key.RightControl),
            Shift = Held(Key.LeftShift, Key.RightShift),
            Alt = Held(Key.LeftAlt, Key.RightAlt),
        };
    }

    internal string DebugLabel(int row)
    {
        if (row < DebugMenu.DebugLabels.Length) return DebugMenu.DebugLabels[row];
        var command = ModDebugRows[row - DebugMenu.DebugLabels.Length];
        return $"{command.Label} [{command.Owner}]";
    }

    internal void EnsureDebugFields()
    {
        while (_host.DebugMenu.DebugFields.Count < DebugRowCount) _host.DebugMenu.DebugFields.Add("");
    }

    internal string ModDebugApply(int row, string field, CharacterId[] selected, Vector3 here, long tick)
    {
        var command = ModDebugRows[row];
        var context = new DebugCommandContext(field, selected, here, tick, _host.Session.Enqueue);
        try
        {
            return command.Run(context) ?? "";
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"mod       {command.Owner}: debug command '{command.Label}' failed: {e}");
            CodeModFaults.Tell(command.Owner, e);
            return $"{command.Owner}: {e.GetBaseException().Message}";
        }
    }

    internal void ModConsoleRun(ModConsoleCommand command, IReadOnlyList<string> words, DevConsole console)
    {
        var snapshot = _host.Session.CurrentSnapshot;
        var selected = snapshot.Characters.Where(c => c.Selected).Select(c => c.Id).ToArray();
        var context = new ConsoleCommandContext(words, selected, _host.Session.Camera.Current.Target, snapshot, _host.Session.CommandTick,
            _host.Session.Enqueue);
        try
        {
            if (command.Run(context) is { Length: > 0 } text) console.Print(text);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"mod       {command.Owner}: console command '{command.Name}' failed: {e}");
            CodeModFaults.Tell(command.Owner, e);
            console.Error($"{command.Owner}: {e.GetBaseException().Message}");
        }
    }

    internal void TellSaveWritten(string folder)
    {
        foreach (ModSystem system in SystemLoader.Systems)
        {
            try
            {
                system.OnSaveWritten(folder);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"mod       {system.FullName}: save-written callback failed: {e.GetType().Name}: {e.Message}");
                CodeModFaults.Tell(system.Mod?.Name ?? system.FullName, e);
            }
        }
    }

    internal void CaptureModData(World world, Data.Save.SaveGame game)
    {
        foreach (ModSystem system in SystemLoader.Systems)
        {
            try
            {
                system.SaveWorldData(world, game.ModData);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"mod       {system.FullName}: world data was not saved: {e.GetType().Name}: {e.Message}");
                CodeModFaults.Tell(system.Mod?.Name ?? system.FullName, e);
            }
        }
    }

    internal void NoticeModChanges(Data.Save.SaveGame save)
    {
    }

    internal void RestoreModData(World world, Data.Save.SaveGame save)
    {
        foreach (ModSystem system in SystemLoader.Systems)
        {
            try
            {
                system.LoadWorldData(world, save.ModData);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"mod       {system.FullName}: world data was not restored: {e.GetType().Name}: {e.Message}");
                CodeModFaults.Tell(system.Mod?.Name ?? system.FullName, e);
            }
        }
    }

    internal void RestoreLuaData(World world, Data.Save.SaveGame save)
    {
    }

    internal void DropUnownedAutonomy(World world)
    {
    }
}

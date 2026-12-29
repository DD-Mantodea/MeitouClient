using HarmonyLib;
using Meitou.Content;
using Meitou.Data.Save;
using Meitou.Game.Settings;
using Meitou.Game.Runtime;
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Modding;
using Meitou.Tests.Simulation;
using SimWorld = Meitou.Simulation.World;

namespace Meitou.Tests.Modding;

/// <summary>
/// The code-mod contract (docs/modding.md): shared assemblies, system anchors, save sidecars, determinism with a mod system.
/// </summary>
[Collection("GlobalModLoaders")]
public class ModdingTests
{
    /// <summary>
    /// A mod system with state of its own: counts ticks and the characters it saw, hashed and saved.
    /// </summary>
    sealed class CountingSystem : ITickSystem, IStateHashed
    {
        public long Seen;

        public void SlowWorld(SimWorld world) => Seen += world.Characters.Count + 1;

        public void Hash(ref StateHasher hasher) => hasher.Add(Seen);
    }

    sealed class Probe(string name) : ITickSystem
    {
        public override string ToString() => name;
    }

    /// <summary>
    /// Extension systems land at their anchors; the standard systems keep their order around them.
    /// </summary>
    [Fact]
    public void Extension_systems_are_spliced_at_their_anchors()
    {
        var data = SyntheticTown.Data(SyntheticTown.Database());
        var walk = new OpenGroundWalkability(SyntheticTown.Ground);
        var plain = StandardSystems.Build(data, walk, new StandardSystemOptions { SynchronousPaths = true }).Systems;
        TickSystemLoader.Add(new SystemFactory("m", "after", SystemAnchor.AfterPart(StandardParts.Combat), _ => new Probe("after combat")));
        TickSystemLoader.Add(new SystemFactory("m", "first", SystemAnchor.Before(StandardParts.Population), _ => new Probe("first")));
        TickSystemLoader.Add(new SystemFactory("m", "left out", SystemAnchor.End, _ => null));
        try
        {
            var options = new StandardSystemOptions { SynchronousPaths = true };
            var spliced = StandardSystems.Build(data, walk, options).Systems.ToList();

            Assert.Equal(plain.Select(s => s.GetType()), spliced.Where(s => s is not Probe).Select(s => s.GetType()));
            Assert.Equal("first", spliced[0].ToString());
            Assert.Equal("after combat", spliced[spliced.FindIndex(s => s is CombatSystem) + 1].ToString());
            Assert.Equal(plain.Count + 2, spliced.Count);
        }
        finally
        {
            TickSystemLoader.Clear();
        }
    }

    /// <summary>
    /// Mod sidecars go into meitou-mods/ with the save, come back on load and copy with a clone, so later saves keep them.
    /// </summary>
    [Fact]
    public void Mod_data_round_trips_through_a_save_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "meitou-mod-save-" + Guid.NewGuid().ToString("N"));

        try
        {
            var game = new SaveBuilder().Game;
            game.ModData["some.mod"] = [1, 2, 3];
            game.ModData["other-mod"] = [];
            game.Write(folder);

            var loaded = SaveGame.Load(folder);

            Assert.True(File.Exists(Path.Combine(folder, SaveFolder.ModDataDirectory, "some.mod.dat")));
            Assert.Equal(game.ModData, loaded.ModData);
            Assert.Equal(game.ModData, loaded.Clone().ModData);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// A hashed mod system is part of the world's state hash, which agrees at 1 and 4 threads.
    /// </summary>
    [Fact]
    public void A_mod_system_keeps_the_world_deterministic_and_hashed()
    {
        var data = SyntheticTown.Data(SyntheticTown.Database());
        var walk = new OpenGroundWalkability(SyntheticTown.Ground);
        ulong Run(int threads)
        {
            var options = new StandardSystemOptions
            {
                Parts = StandardParts.Population | StandardParts.Movement, SynchronousPaths = true,
            };
            using var world = new SimWorld(new WorldSettings { Seed = 5, Threads = threads, MinPartitionSize = 4, PublishSnapshots = false },
                walk, StandardSystems.Build(data, walk, options).Systems);
            world.Commands.Enqueue(new FocusCommand(SyntheticTown.Centre) { Tick = 0 });
            world.RunTicks(60);
            return world.StateHash();
        }

        ulong withoutMods = Run(1);
        TickSystemLoader.Add(new SystemFactory("m", "count", SystemAnchor.AfterPart(StandardParts.Movement), _ => new CountingSystem()));
        try
        {
            ulong one = Run(1);
            Assert.Equal(one, Run(4));
            Assert.NotEqual(withoutMods, one);
        }
        finally
        {
            TickSystemLoader.Clear();
        }
    }
}

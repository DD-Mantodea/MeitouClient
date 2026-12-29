using Meitou.Game.Modding;
using Meitou.Game.Modding.Content;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Modding;
using Meitou.Simulation.Network;
using Meitou.Simulation.Production;
using Xunit;

namespace Meitou.Tests.Modding;

[Collection("GlobalModLoaders")]
public sealed class ModSimulationContentTests
{
    sealed class ProbeTick : ITickSystem;
    sealed class ProbeSnapshot;

    sealed class ProbeTickSystem : ModTickSystem
    {
        public override SystemAnchor Anchor => SystemAnchor.Before(StandardParts.Movement);
        protected override ITickSystem CreateSystem(SystemBuildContext context) => new ProbeTick();
    }

    sealed class ProbeCondition : ModDialogueCondition
    {
        protected override bool Check(DialogueCheck check) => true;
    }

    sealed class ProbeEffect : ModDialogueEffect
    {
        protected override void Apply(DialogueAct act) { }
    }

    sealed class ProbeMove : ModCombatMove
    {
        protected override CombatMove? TryMove(Meitou.Simulation.World world, CharacterId id, long tick) => null;
    }

    sealed class ProbeItemUse : ModItemUse
    {
        public override string ItemRecord => "probe-item";
        protected override bool Use(ItemUse use) => false;
    }

    sealed class ProbeJob : ModJob
    {
        public override string JobName => "Probe Job";
        protected override IReadOnlyList<ModJobOffer> CreateOffers() =>
            [new ModJobOffer(Type, ["test-building"], "Probe work", ModJobTakers.People)];
    }

    sealed class ProbeGoal : ModGoal
    {
        public override string GoalName => "Probe Goal";
    }

    sealed class ProbeFurniture : ModFurnitureUse
    {
        public override FurnitureUse Furniture { get; } = new("test-building", []);
    }

    sealed record ProbeCommand : SimCommand;

    sealed class ProbeCodec : ICommandCodec<ProbeCommand>
    {
        public void Write(BinaryWriter writer, ProbeCommand command) { }
        public ProbeCommand Read(BinaryReader reader, long tick) => new() { Tick = tick };
    }

    sealed class ProbeCommandContent : ModCommand
    {
        public override ModCommandType CreateEntry(string owner) => ModCommandType.Of(owner, "probe", new ProbeCodec(), null);
    }

    sealed class ProbeExtraCodec : ISnapshotExtraCodec<ProbeSnapshot>
    {
        public void Write(BinaryWriter writer, ProbeSnapshot extra) { }
        public ProbeSnapshot Read(BinaryReader reader) => new();
    }

    sealed class ProbeExtraContent : ModSnapshotExtra
    {
        public override ModExtraType CreateEntry(string owner) => ModExtraType.Of(owner, "probe", new ProbeExtraCodec());
    }

    [Fact]
    public void Simulation_content_types_register_into_their_domain_loaders_without_extensions_bag()
    {
        var tick = new ProbeTickSystem();
        var condition = new ProbeCondition();
        var effect = new ProbeEffect();
        var move = new ProbeMove();
        var itemUse = new ProbeItemUse();
        var job = new ProbeJob();
        var goal = new ProbeGoal();
        var furniture = new ProbeFurniture();
        var command = new ProbeCommandContent();
        var extra = new ProbeExtraContent();
        var mod = new Mod { Loading = true };

        try
        {
            foreach (var content in new ModType[] { tick, condition, effect, move, itemUse, job, goal, furniture, command, extra })
                Assert.True(mod.AddContent(content));
        }
        finally
        {
            mod.Loading = false;
        }

        try
        {
            var factory = Assert.Single(TickSystemLoader.All);
            Assert.Equal(SystemAnchor.Before(StandardParts.Movement), factory.Anchor);
            Assert.IsType<ProbeTick>(factory.Create(null!));

            Assert.Equal(condition.Code, Assert.Single(DialogueConditionLoader.All).Key);
            Assert.Equal(effect.Code, Assert.Single(DialogueEffectLoader.All).Key);
            Assert.True(condition.Code >= ModCode.FirstModCode);
            Assert.Single(CombatMoveLoader.All);
            Assert.True(ItemUseLoader.TryGet("probe-item", out _));
            Assert.Single(JobLoader.NamesByType);
            Assert.Equal((job.Type, "Mod"), (Assert.Single(JobLoader.NamesByType).Key, TaskTypeLoader.OwnerOf(job.Type)));
            Assert.Equal(job.Type, Assert.Single(JobLoader.AllOffers).Type);
            Assert.Single(GoalLoader.All);
            Assert.True(goal.Type >= (TaskType)ModCode.FirstModCode);
            Assert.NotEqual(job.Type, goal.Type);
            Assert.True(FurnitureLoader.All.ContainsKey("test-building"));
            Assert.Equal(1, CommandLoader.Count);
            Assert.Equal(1, SnapshotExtraLoader.Count);
        }
        finally
        {
            mod.UnloadContent();
            ModLoader.Unload();
        }

        Assert.Empty(TickSystemLoader.All);
        Assert.Empty(DialogueConditionLoader.All);
        Assert.Empty(DialogueEffectLoader.All);
        Assert.Empty(CombatMoveLoader.All);
        Assert.Empty(ItemUseLoader.All);
        Assert.Empty(JobLoader.NamesByType);
        Assert.Empty(GoalLoader.All);
        Assert.Empty(TaskTypeLoader.All);
        Assert.Empty(FurnitureLoader.All);
        Assert.Equal(0, CommandLoader.Count);
        Assert.Equal(0, SnapshotExtraLoader.Count);
    }
}

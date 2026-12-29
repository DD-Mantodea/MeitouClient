using Meitou.Game.Modding;
using Meitou.Game.Modding.Content;
using Meitou.Game.Modding.Loaders;
using Meitou.Game.Runtime;
using Xunit;

namespace Meitou.Tests.Modding;

public sealed class ModTypeLifecycleTests
{
    sealed class ProbeFrameHook(List<string> order) : ModFrameHook
    {
        public override void Load() => order.Add("load:hook");
        public override void SetStaticDefaults() => order.Add("defaults:hook");
        public override void UpdateFrame(ModFrame frame) => order.Add("frame:hook");
        public override void Unload() => order.Add("unload:hook");
    }

    sealed class ProbeConfig : ModConfig
    {
        [Setting("Amount", Min = 0, Max = 10)]
        public int Amount { get; set; } = 3;
    }

    [Fact]
    public void Content_objects_register_through_their_loaders_and_follow_mod_lifecycle()
    {
        var order = new List<string>();
        var hook = new ProbeFrameHook(order);
        var config = new ProbeConfig();
        var mod = new Mod { Loading = true };
        try
        {
            Assert.True(mod.AddContent(hook));
            Assert.True(mod.AddContent(config));
        }
        finally
        {
            mod.Loading = false;
        }

        mod.SetupContent();

        Assert.Same(hook, Assert.Single(FrameLoader.Hooks));
        var group = Assert.Single(SettingsLoader.Groups);
        Assert.Equal("Mod", group.ModId);
        Assert.Equal("Amount", Assert.Single(group.Settings).Key);
        Assert.Equal(["load:hook", "defaults:hook"], order);

        hook.UpdateFrame(null!);
        Assert.Equal(["load:hook", "defaults:hook", "frame:hook"], order);

        mod.UnloadContent();
        Assert.Equal(["load:hook", "defaults:hook", "frame:hook", "unload:hook"], order);

        FrameLoader.Unload();
        SettingsLoader.Unload();
        ContentCache.Unload();
        Assert.Empty(FrameLoader.Hooks);
        Assert.Empty(SettingsLoader.Groups);
    }
}

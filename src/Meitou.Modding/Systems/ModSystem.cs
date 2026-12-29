using Meitou.ModdingNext.Content;

namespace Meitou.ModdingNext.Systems;

/// <summary>
/// A general-purpose code system; any number of types may derive from it in one Mod.
/// </summary>
public abstract class ModSystem : ModType
{
    protected override void ValidateType()
    {
        base.ValidateType();
    }

    protected override void Register()
    {
        SystemLoader.Add(this);
    }

    public virtual void OnModLoad() { }

    public virtual void OnModUnload() { }

    public virtual void PostSetupContent() { }

    public override void SetupContent() => SetStaticDefaults();
}

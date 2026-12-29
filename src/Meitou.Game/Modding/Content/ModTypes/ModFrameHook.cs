using Meitou.Game.Modding.Loaders;
using Meitou.Game.Runtime;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// A display-side per-frame content object. The loader owns registration and fault isolation; the hook only
/// implements its behavior for the supplied frame.
/// </summary>
public abstract class ModFrameHook : ModType
{
    protected sealed override void Register() => FrameLoader.Add(this);

    /// <summary>Called on the host thread for each displayed world frame before rendering.</summary>
    public virtual void UpdateFrame(ModFrame frame) { }
}

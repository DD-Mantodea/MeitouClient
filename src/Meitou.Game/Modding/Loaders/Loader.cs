using Meitou.Game.Modding.Content;

namespace Meitou.Game.Modding.Loaders;

/// <summary>
/// The shared registration and lifecycle operations of a content Loader.
/// </summary>
public interface ILoader
{
    /// <summary>
    /// Resizes engine-side tables after content registration.
    /// </summary>
    internal void ResizeArrays() { }

    /// <summary>
    /// Releases the Loader's content on whole-generation unload.
    /// </summary>
    internal void Unload() { }
}

/// <summary>
/// Base class for Loaders that own one kind of engine content.
/// </summary>
public abstract class Loader : ILoader
{
    /// <summary>
    /// The number of vanilla entries reserved before modded entries.
    /// </summary>
    public int VanillaCount { get; private set; }

    /// <summary>
    /// The number of vanilla plus modded entries currently reserved.
    /// </summary>
    public int TotalCount { get; private set; }

    /// <summary>
    /// Reserves the vanilla entries before any Mod registers content.
    /// </summary>
    internal void Initialize(int vanillaCount)
    {
        VanillaCount = vanillaCount;
        TotalCount = vanillaCount;
    }

    /// <summary>
    /// Reserves the next numeric entry slot.
    /// </summary>
    protected int Reserve() => TotalCount++;

    /// <summary>
    /// Resizes engine-side tables after content registration.
    /// </summary>
    internal virtual void ResizeArrays() { }

    /// <summary>
    /// Releases the Loader's content on whole-generation unload.
    /// </summary>
    internal virtual void Unload()
    {
        TotalCount = VanillaCount;
    }

    void ILoader.ResizeArrays() => ResizeArrays();

    void ILoader.Unload() => Unload();
}

/// <summary>
/// Base class for a Loader that registers one concrete <see cref="ModType"/> family.
/// </summary>
public abstract class Loader<T> : Loader where T : ModType
{
    private readonly List<T> _items = [];

    /// <summary>
    /// The registered content instances in registration order.
    /// </summary>
    public IReadOnlyList<T> Items => _items;

    /// <summary>
    /// Registers one instance, assigns its numeric slot, and records it for lookup.
    /// </summary>
    public int Register(T instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        int id = Reserve();

        ModTypeLookup<T>.Register(instance);
        _items.Add(instance);

        return id;
    }

    /// <summary>
    /// Gets a registered instance from its reserved slot, or null for a vanilla or invalid slot.
    /// </summary>
    public T? Get(int id)
    {
        if (id < VanillaCount || id >= TotalCount)
            return null;

        return _items[id - VanillaCount];
    }

    /// <summary>
    /// Clears all registered instances and restores the vanilla slot count.
    /// </summary>
    internal override void Unload()
    {
        base.Unload();
        _items.Clear();
    }
}

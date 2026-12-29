using Meitou.Game.Modding.Interfaces;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// Base class for automatically discovered content with the common tModLoader lifecycle.
/// </summary>
public abstract class ModType : IModLoadable, IModType
{
    public Mod Mod { get; internal set; } = null!;

    public virtual string Name => GetType().Name;

    public string FullName => $"{Mod?.Name ?? "Meitou"}/{Name}";

    void IModLoadable.Load(Mod mod)
    {
        ValidateType();

        Mod = mod;

        InitTemplateInstance();
        Load();
        Register();
    }

    public virtual void Load() { }

    public virtual bool IsLoadingEnabled(Mod mod) => true;

    protected abstract void Register();

    public virtual void SetupContent() => SetStaticDefaults();

    public virtual void SetStaticDefaults() { }

    public virtual void Unload() { }

    protected virtual void InitTemplateInstance() { }

    protected virtual void ValidateType() { }
}

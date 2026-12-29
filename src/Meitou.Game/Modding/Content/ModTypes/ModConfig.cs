using Meitou.Game.Modding.Loaders;
using Meitou.Game.Runtime;

namespace Meitou.Game.Modding.Content;

/// <summary>
/// A mod-owned settings object. Public properties marked with <see cref="SettingAttribute"/> are discovered by the
/// settings loader and published as a runtime <see cref="ModSettingsGroup"/>.
/// </summary>
public abstract class ModConfig : ModType
{
    protected sealed override void Register()
    {
        ModTypeLookup<ModConfig>.Register(this);
        string modName = Mod.Name ?? "Mod";
        SettingsLoader.Add(new ModSettingsGroup(modName, modName, this));
    }
}

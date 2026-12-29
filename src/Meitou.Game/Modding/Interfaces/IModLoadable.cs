using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Meitou.Game.Modding.Interfaces;

public interface IModLoadable : IAutoLoad<IModLoadable.AutoLoadImpl>
{
    void Load(Mod mod);

    virtual bool IsLoadingEnabled(Mod mod) => true;

    void Unload();

    public class AutoLoadImpl : IAutoLoad
    {
        public static void AutoLoad(Mod mod, Type type)
        {
            if (type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes) is { } ctor)
                mod.AddContent((IModLoadable)ctor.Invoke(null));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace Meitou.Game.Modding.Interfaces;

public interface IAutoLoad
{
    static abstract void AutoLoad(Mod mod, Type type);
}

public interface IAutoLoad<T> where T : IAutoLoad { }

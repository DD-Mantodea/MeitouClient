using System;
using System.Collections.Generic;
using System.Text;

namespace Meitou.Game.Commands;

public interface ICommandArgument<T>
{
    T Parse(ArgumentReader reader);
}

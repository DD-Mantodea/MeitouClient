using System;
using System.Collections.Generic;
using System.Text;
using Meitou.Game.Commands;

namespace Meitou.Game.Commands.Arguments;

public class IntArgument : ICommandArgument<int>
{
    public int Parse(ArgumentReader reader) => reader.ReadInt();
}

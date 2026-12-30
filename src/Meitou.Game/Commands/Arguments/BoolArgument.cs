using System;
using System.Collections.Generic;
using System.Text;
using Meitou.Game.Commands;

namespace Meitou.Game.Commands.Arguments;

public class BoolArgument : ICommandArgument<bool>
{
    public bool Parse(ArgumentReader reader) => reader.ReadBool();
}
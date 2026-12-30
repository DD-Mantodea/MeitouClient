using System;
using System.Collections.Generic;
using System.Text;
using Meitou.Game.Commands;

namespace Meitou.Game.Commands.Arguments;

public class StringArgument : ICommandArgument<string>
{
    public string Parse(ArgumentReader reader) => reader.ReadString();
}

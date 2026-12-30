using System;
using System.Collections.Generic;
using System.Text;
using Meitou.Game.Commands;

namespace Meitou.Game.Commands.Nodes;

public sealed class ArgumentNode<T, K>(string name, ICommandArgument<K> type) : CommandNode<T>(name) where T : ICommandSource
{
    public ICommandArgument<K> Type = type;

    public override bool IsArgument => true;

    public override object? Parse(ArgumentReader reader)
    {
        return Type.Parse(reader);
    }
}

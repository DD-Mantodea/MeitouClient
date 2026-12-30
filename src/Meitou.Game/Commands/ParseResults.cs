using System;
using System.Collections.Generic;
using System.Text;

namespace Meitou.Game.Commands;

public sealed class ParseResults<T>(T source, Command<T>? command, Dictionary<string, object> arguments, CommandSyntaxException? exception) where T : ICommandSource
{
    public T Source { get; } = source;

    public Command<T>? Command { get; } = command;

    public Dictionary<string, object> Arguments { get; } = arguments;

    public CommandSyntaxException? Exception { get; } = exception;

    public bool Success => Command is not null && Exception is null;
}

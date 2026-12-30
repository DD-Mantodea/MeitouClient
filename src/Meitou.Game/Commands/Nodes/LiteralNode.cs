using System;
using System.Collections.Generic;
using System.Text;
using Meitou.Game.Commands;

namespace Meitou.Game.Commands.Nodes;

public sealed class LiteralNode<T>(string literal) : CommandNode<T>(literal) where T : ICommandSource
{
    public string Literal => Name;

    public override object? Parse(ArgumentReader reader)
    {
        if (!reader.CanRead(Literal.Length))
            throw new CommandSyntaxException($"Expected '{Literal}'", reader.String, reader.Cursor);

        if (string.Compare(reader.String, reader.Cursor, Literal, 0, Literal.Length, StringComparison.Ordinal) != 0)
            throw new CommandSyntaxException($"Expected '{Literal}'", reader.String, reader.Cursor);

        var end = reader.Cursor + Literal.Length;

        if (end < reader.Length && !char.IsWhiteSpace(reader.String[end]))
            throw new CommandSyntaxException($"Expected whitespace after '{Literal}'", reader.String, end);

        reader.SetCursor(end);

        return null;
    }
}

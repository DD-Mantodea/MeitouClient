using System;
using Meitou.Game.Commands.Nodes;

namespace Meitou.Game.Commands;

public sealed class CommandDispatcher<T> where T : ICommandSource
{
    private readonly LiteralNode<T> _root = new("");

    public LiteralNode<T> Root => _root;

    public void Register(CommandNode<T> node) => _root.Add(node);

    public ParseResults<T> Parse(string input, T source)
    {
        var reader = new ArgumentReader(input);

        reader.SkipWhitespace();

        var node = FindExectuable(_root, reader, [], out var arguments, out var exception);

        if (node?.Command is not null)
            return new(source, node.Command, arguments!, null);

        exception ??= new("Unknown or incomplete command", input, reader.Cursor);

        return new(source, null, [], exception);
    }

    public int Execute(ParseResults<T> parseResults)
    {
        if (parseResults.Exception is not null)
            throw parseResults.Exception;

        if (parseResults.Command is null)
            throw new CommandSyntaxException("Unknown or incomplete command", "", 0);

        var context = new CommandContext<T>(parseResults.Source, parseResults.Arguments);

        return parseResults.Command(context);
    }

    public int Execute(string input, T source) => Execute(Parse(input, source));

    private static CommandNode<T>? FindExectuable(CommandNode<T> parent, ArgumentReader reader, Dictionary<string, object> arguments, out Dictionary<string, object>? parsedArguments, out CommandSyntaxException? syntaxException)
    {
        parsedArguments = null;

        syntaxException = null;

        CommandNode<T>? bestCommand = null;

        Dictionary<string, object>? bestArguments = null;

        foreach (var child in parent.Children.OrderBy(node => node.IsArgument))
        {
            var childReader = new ArgumentReader(reader);

            var childArguments = new Dictionary<string, object>(arguments);

            try
            {
                childReader.SkipWhitespace();

                var start = childReader.Cursor;

                var value = child.Parse(childReader);

                if (childReader.Cursor == start)
                    continue;

                if (child.IsArgument && value is not null)
                    childArguments[child.Name] = value;

                childReader.SkipWhitespace();

                if (!childReader.CanRead())
                {
                    if (child.Command is not null)
                    {
                        bestCommand = child;

                        bestArguments = childArguments;
                    }
                    else RecordError(new("Incomplete command", childReader.String, childReader.Cursor), ref syntaxException);

                    continue;
                }

                if (child.Children.Count == 0)
                {
                    RecordError(new("Unexpected trailing input", childReader.String, childReader.Cursor), ref syntaxException);

                    continue;
                }

                var descendant = FindExectuable(child, childReader, childArguments, out var descendantArguments, out var descendantException);

                if (descendant is not null)
                {
                    bestCommand = descendant;

                    bestArguments = descendantArguments;
                }
                else if (descendantException is not null)
                    RecordError(descendantException, ref syntaxException);
            }
            catch (CommandSyntaxException exception)
            {
                RecordError(exception, ref syntaxException);
            }
        }

        parsedArguments = bestArguments;

        return bestCommand;
    }

    private static void RecordError(CommandSyntaxException exception, ref CommandSyntaxException? current)
    {
        if (current is null || exception.Cursor > current.Cursor)
            current = exception;
    }
}

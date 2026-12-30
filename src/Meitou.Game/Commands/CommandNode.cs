namespace Meitou.Game.Commands;

public delegate int Command<T>(CommandContext<T> context) where T : ICommandSource;

public abstract class CommandNode<T>(string name) where T : ICommandSource
{
    private readonly List<CommandNode<T>> _children = [];

    public List<CommandNode<T>> Children => _children;

    public string Name = name;

    public Command<T>? Command { get; set; }

    public virtual bool IsArgument => false;

    public void Add(CommandNode<T> node)
    {
        foreach (var child in _children)
            if (child.GetType() == node.GetType() && child.Name == node.Name)
                return;

        _children.Add(node);
    }

    public abstract object? Parse(ArgumentReader reader);

    public CommandNode<T> Then(CommandNode<T> child)
    {
        Add(child);

        return this;
    }

    public CommandNode<T> Execute(Command<T> command)
    {
        Command = command;

        return this;
    }
}

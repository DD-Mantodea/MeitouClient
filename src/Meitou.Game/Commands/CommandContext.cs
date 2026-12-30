using System;
using System.Collections.Generic;
using System.Text;

namespace Meitou.Game.Commands;

public sealed class CommandContext<T>(T source, IReadOnlyDictionary<string, object> arguments) where T : ICommandSource
{
    private readonly IReadOnlyDictionary<string, object> _arguments = arguments;

    public T Source = source;

    public K Get<K>(string name)
    {
        return !_arguments.TryGetValue(name, out object? value)
            ? throw new KeyNotFoundException($"Argument '{name}' does not exist.")
            : value is not K result ? throw new InvalidCastException($"Argument '{name}' is not of type {typeof(T).Name}.") : result;
    }

    public string GetString(string name) => Get<string>(name);

    public int GetInt(string name) => Get<int>(name);

    public bool GetBool(string name) => Get<bool>(name);
}

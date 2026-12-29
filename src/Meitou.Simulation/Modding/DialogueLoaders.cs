namespace Meitou.Simulation.Modding;

/// <summary>Assigns condition ids and dispatches registered dialogue conditions.</summary>
public static class DialogueConditionLoader
{
    static readonly SortedDictionary<int, DialogueConditionHandler> Handlers = [];
    static int s_next = ModCode.FirstAssignable;

    public static IReadOnlyDictionary<int, DialogueConditionHandler> All => Handlers;

    public static DialogueConditionHandler? HandlerOf(int code) => Handlers.GetValueOrDefault(code);

    internal static int Add(string owner, DialogueConditionHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        int code = s_next++;
        Handlers.Add(code, handler);
        return code;
    }

    internal static void Clear()
    {
        Handlers.Clear();
        s_next = ModCode.FirstAssignable;
    }
}

/// <summary>Assigns effect ids and dispatches registered dialogue effects.</summary>
public static class DialogueEffectLoader
{
    static readonly SortedDictionary<int, DialogueEffectHandler> Handlers = [];
    static int s_next = ModCode.FirstAssignable;

    public static IReadOnlyDictionary<int, DialogueEffectHandler> All => Handlers;

    public static DialogueEffectHandler? HandlerOf(int code) => Handlers.GetValueOrDefault(code);

    internal static int Add(string owner, DialogueEffectHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        int code = s_next++;
        Handlers.Add(code, handler);
        return code;
    }

    internal static void Clear()
    {
        Handlers.Clear();
        s_next = ModCode.FirstAssignable;
    }
}

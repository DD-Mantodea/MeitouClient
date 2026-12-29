using System.Runtime.ExceptionServices;

namespace Meitou.Game.Modding.Core;

/// <summary>
/// Shared helpers used by the tModLoader-style content pipeline.
/// </summary>
internal static class LoaderUtils
{
    /// <summary>
    /// Runs the action for each item, collects failures, then rethrows once.
    /// </summary>
    internal static void ForEachAndAggregateExceptions<T>(IEnumerable<T> items, Action<T> action)
    {
        var exceptions = new List<Exception>();

        foreach (T item in items)
        {
            try
            {
                action(item);
            }
            catch (Exception exception)
            {
                exception.Data["contentType"] = item is Type type ? type : item?.GetType();
                exceptions.Add(exception);
            }
        }

        RethrowAggregatedExceptions(exceptions);
    }

    /// <summary>
    /// Rethrows one failure unchanged or all failures as one aggregate.
    /// </summary>
    internal static void RethrowAggregatedExceptions(IReadOnlyCollection<Exception> exceptions)
    {
        if (exceptions.Count == 1)
            ExceptionDispatchInfo.Capture(exceptions.Single()).Throw();

        if (exceptions.Count > 0)
            throw new AggregateException(exceptions);
    }
}

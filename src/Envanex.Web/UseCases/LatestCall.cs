namespace Envanex.Web.UseCases;

/// <summary>
/// Lets a component ask again before it has its answer. A newer call cancels the one before it, and only
/// the newest call's answer is ever handed back, in whatever order the answers come.
/// </summary>
/// <remarks>
/// Used from the renderer's own context only, as every member of a component is, so it takes no lock.
/// The token sources are not disposed: one without a timer or a wait handle holds nothing, and a call that
/// was cancelled may end inside the very <c>Cancel</c> that ended it.
/// </remarks>
public sealed class LatestCall : IDisposable
{
    private CancellationTokenSource? _current;
    private bool _disposed;

    /// <summary>Whether the newest call is still on its way.</summary>
    public bool IsRunning => _current is not null;

    /// <summary>
    /// Makes the call, and cancels the one that is on its way.
    /// </summary>
    /// <returns>
    /// The answer, or null when a newer call or the component's end has overtaken this one: the caller
    /// then has nothing left to do.
    /// </returns>
    public async Task<T?> RunAsync<T>(Func<CancellationToken, Task<T>> call)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(call);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var mine = new CancellationTokenSource();
        var superseded = _current;
        _current = mine;
        superseded?.Cancel();

        try
        {
            var answer = await call(mine.Token);

            return _current == mine ? answer : null;
        }
        catch (OperationCanceledException) when (mine.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            if (_current == mine)
            {
                _current = null;
            }
        }
    }

    public void Dispose()
    {
        _disposed = true;

        var current = _current;
        _current = null;
        current?.Cancel();
    }
}

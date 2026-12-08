using System.Diagnostics;
using System.Reflection;
using Envanex.Web.Authentication;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// A dedicated background thread a test started, and how its action ended.
/// </summary>
/// <param name="Thread">The thread, whose wait state a test may observe.</param>
/// <param name="Completion">Completes when the action returns; faults with the action's exception.</param>
internal sealed record TestThread(Thread Thread, Task Completion);

/// <summary>
/// What the circuit tests need to order threads around the provider's lock without a seam in
/// <c>src/</c>: the lock itself, threads whose wait state can be observed, and that observation.
/// </summary>
/// <remarks>
/// A thread's state is used here only as evidence in tests, never to synchronize production code;
/// Learn's <c>Thread.ThreadState</c> page warns against the latter.
/// </remarks>
internal static class ProviderLockProbe
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(5);

    /// <summary>
    /// The provider's single <see cref="System.Threading.Lock"/> field, found by reflection.
    /// </summary>
    /// <exception cref="InvalidOperationException">The provider does not hold exactly one.</exception>
    public static System.Threading.Lock FindLock(RevalidatingIdentityAuthenticationStateProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        var fields = provider.GetType()
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(field => field.FieldType == typeof(System.Threading.Lock))
            .ToList();

        if (fields.Count != 1)
        {
            throw new InvalidOperationException(
                $"The provider must hold exactly one System.Threading.Lock field; it holds {fields.Count}.");
        }

        return (System.Threading.Lock?)fields[0].GetValue(provider)
            ?? throw new InvalidOperationException("The provider's lock field is null.");
    }

    /// <summary>
    /// Runs <paramref name="action"/> on a dedicated background thread, so that its wait state is
    /// observable and a stuck thread cannot keep the test process alive.
    /// </summary>
    public static TestThread StartThread(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var thread = new Thread(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        })
        {
            IsBackground = true,
            Name = "Provider test thread",
        };

        thread.Start();

        return new TestThread(thread, completion.Task);
    }

    /// <summary>
    /// Completes once <paramref name="thread"/>'s state includes
    /// <see cref="System.Threading.ThreadState.WaitSleepJoin"/>.
    /// </summary>
    /// <exception cref="TimeoutException">
    /// The thread was not seen waiting within <paramref name="bound"/>, or it ended first.
    /// </exception>
    public static async Task WaitUntilBlockedAsync(Thread thread, TimeSpan bound)
    {
        ArgumentNullException.ThrowIfNull(thread);

        var started = Stopwatch.GetTimestamp();

        while (true)
        {
            var state = thread.ThreadState;

            if ((state & System.Threading.ThreadState.WaitSleepJoin) != 0)
            {
                return;
            }

            if ((state & System.Threading.ThreadState.Stopped) != 0)
            {
                throw new TimeoutException($"Thread {thread.ManagedThreadId} ended without being seen waiting.");
            }

            if (Stopwatch.GetElapsedTime(started) > bound)
            {
                throw new TimeoutException(
                    $"Thread {thread.ManagedThreadId} was not seen waiting within {bound.TotalSeconds} s; its state was {state}.");
            }

            await Task.Delay(PollInterval);
        }
    }
}

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using Envanex.Application.Authentication.Models;
using Microsoft.Extensions.Time.Testing;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// What the session host's <see cref="ControllableSessionStateReader"/> does with each user's reads.
/// Per user, so that a test's assertions and holds touch its own user only.
/// </summary>
internal sealed class SessionReaderControl
{
    private readonly FakeTimeProvider _clock;
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, UserReadControl> _users = [];

    public SessionReaderControl(FakeTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        _clock = clock;
    }

    /// <summary>The user's control, created on first use; every user starts in Pass.</summary>
    public UserReadControl For(Guid userId)
    {
        lock (_gate)
        {
            if (!_users.TryGetValue(userId, out var control))
            {
                control = new UserReadControl(_clock);
                _users.Add(userId, control);
            }

            return control;
        }
    }

    /// <summary>
    /// Every user back to Pass; held and hung reads released and awaited; records cleared.
    /// </summary>
    public async Task ResetAsync()
    {
        List<UserReadControl> controls;

        lock (_gate)
        {
            controls = [.. _users.Values];
            _users.Clear();
        }

        foreach (var control in controls)
        {
            control.Pass();
            await control.ReleaseAsync();
        }
    }
}

/// <summary>
/// One user's reads: how the next ones behave, and what the past ones received and how they ended.
/// </summary>
/// <remarks>
/// Every release completes its read through a <see cref="TaskCompletionSource"/> created with
/// <see cref="TaskCreationOptions.RunContinuationsAsynchronously"/>, so a release never runs the code
/// under test inside the release call.
/// </remarks>
internal sealed class UserReadControl
{
    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _clock;
    private readonly Lock _gate = new();
    private readonly List<RecordedRead> _reads = [];
    private readonly List<PendingRead> _pending = [];
    private readonly Dictionary<int, TaskCompletionSource<RecordedRead>> _callSignals = [];
    private ReadMode _mode = ReadMode.Pass;
    private Exception? _exception;
    private TimeSpan? _advanceDuringNextCall;

    public UserReadControl(FakeTimeProvider clock)
    {
        _clock = clock;
    }

    private enum ReadMode
    {
        Pass,
        Hang,
        HangObservingToken,
        Throw,
        SnapshotAndHold,
    }

    public int CallCount
    {
        get
        {
            lock (_gate)
            {
                return _reads.Count;
            }
        }
    }

    /// <summary>This user's calls, in order.</summary>
    public IReadOnlyList<RecordedRead> Reads
    {
        get
        {
            lock (_gate)
            {
                return [.. _reads];
            }
        }
    }

    /// <summary>The next reads go to the real store.</summary>
    public void Pass() => SetMode(ReadMode.Pass, exception: null);

    /// <summary>
    /// The next reads never complete on their own. With <paramref name="observeToken"/>, each
    /// completes cancelled when its token fires. A released one continues to the real store.
    /// </summary>
    public void Hang(bool observeToken)
        => SetMode(observeToken ? ReadMode.HangObservingToken : ReadMode.Hang, exception: null);

    /// <summary>The next reads throw <paramref name="exception"/>.</summary>
    public void Throw(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        SetMode(ReadMode.Throw, exception);
    }

    /// <summary>
    /// The next reads read the real store at once and return that result when released, ignoring
    /// their token.
    /// </summary>
    public void SnapshotAndHold() => SetMode(ReadMode.SnapshotAndHold, exception: null);

    /// <summary>
    /// Inside the next call, before its mode applies, advances the clock by <paramref name="by"/>.
    /// </summary>
    public void AdvanceClockDuringNextCall(TimeSpan by)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(by, TimeSpan.Zero);

        lock (_gate)
        {
            _advanceDuringNextCall = by;
        }
    }

    /// <summary>
    /// Completes once call <paramref name="callNumber"/> (1-based) has been made and has reached
    /// its mode: for <see cref="SnapshotAndHold"/>, once its snapshot has been read. Fails after a
    /// real-time bound of 10 s.
    /// </summary>
    public async Task<RecordedRead> WaitForCallAsync(int callNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(callNumber, 1);

        Task<RecordedRead> signalled;

        lock (_gate)
        {
            signalled = GetCallSignal(callNumber).Task;
        }

        try
        {
            return await signalled.WaitAsync(RealTimeBound);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException(
                $"Read call {callNumber} did not arrive within {RealTimeBound.TotalSeconds} s; {CallCount} arrived.",
                exception);
        }
    }

    /// <summary>
    /// Releases every held or hung read; a released hung read continues to the real store. Awaits
    /// their completion within a real-time bound of 10 s.
    /// </summary>
    public async Task ReleaseAsync()
    {
        List<PendingRead> pending;

        lock (_gate)
        {
            pending = [.. _pending];
            _pending.Clear();
        }

        foreach (var read in pending)
        {
            read.Release.TrySetResult();
        }

        await Task.WhenAll(pending.Select(read => read.Record.Completion)).WaitAsync(RealTimeBound);
    }

    internal async Task<SessionUserState?> ReadAsync(
        Func<CancellationToken, Task<SessionUserState?>> readStore,
        CancellationToken ct)
    {
        var completion = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        RecordedRead record;
        ReadMode mode;
        Exception? toThrow;
        TimeSpan? advance;
        PendingRead? pending = null;

        lock (_gate)
        {
            record = new RecordedRead(_reads.Count + 1, ct, completion.Task);
            _reads.Add(record);

            mode = _mode;
            toThrow = _exception;
            advance = _advanceDuringNextCall;
            _advanceDuringNextCall = null;

            if (mode is ReadMode.Hang or ReadMode.HangObservingToken or ReadMode.SnapshotAndHold)
            {
                pending = new PendingRead(record);
                _pending.Add(pending);
            }
        }

        try
        {
            if (advance is { } by)
            {
                _clock.Advance(by);
            }

            var result = mode switch
            {
                ReadMode.Pass => await PassAsync(record, readStore, ct),
                ReadMode.Throw => ThrowInjected(record, toThrow!),
                ReadMode.Hang => await HangAsync(record, pending!, observeToken: false, readStore, ct),
                ReadMode.HangObservingToken => await HangAsync(record, pending!, observeToken: true, readStore, ct),
                ReadMode.SnapshotAndHold => await SnapshotAndHoldAsync(record, pending!, readStore),
                _ => throw new InvalidOperationException($"Unknown read mode {mode}."),
            };

            completion.TrySetResult(null);

            return result;
        }
        catch (Exception exception)
        {
            completion.TrySetResult(exception);

            throw;
        }
    }

    private async Task<SessionUserState?> PassAsync(
        RecordedRead record,
        Func<CancellationToken, Task<SessionUserState?>> readStore,
        CancellationToken ct)
    {
        SignalCall(record);

        return await readStore(ct);
    }

    private SessionUserState? ThrowInjected(RecordedRead record, Exception exception)
    {
        SignalCall(record);

        throw exception;
    }

    private async Task<SessionUserState?> HangAsync(
        RecordedRead record,
        PendingRead pending,
        bool observeToken,
        Func<CancellationToken, Task<SessionUserState?>> readStore,
        CancellationToken ct)
    {
        SignalCall(record);

        if (observeToken)
        {
            await pending.Release.Task.WaitAsync(ct);
        }
        else
        {
            await pending.Release.Task;
        }

        return await readStore(ct);
    }

    private async Task<SessionUserState?> SnapshotAndHoldAsync(
        RecordedRead record,
        PendingRead pending,
        Func<CancellationToken, Task<SessionUserState?>> readStore)
    {
        SessionUserState? snapshot = null;
        ExceptionDispatchInfo? failure = null;

        try
        {
            snapshot = await readStore(CancellationToken.None);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            // Signalled after the snapshot, so that a test that changes the store once the call has
            // arrived cannot change what the snapshot saw.
            SignalCall(record);
        }

        await pending.Release.Task;

        failure?.Throw();

        return snapshot;
    }

    private void SetMode(ReadMode mode, Exception? exception)
    {
        lock (_gate)
        {
            _mode = mode;
            _exception = exception;
        }
    }

    private void SignalCall(RecordedRead record)
    {
        lock (_gate)
        {
            GetCallSignal(record.Number).TrySetResult(record);
        }
    }

    private TaskCompletionSource<RecordedRead> GetCallSignal(int callNumber)
    {
        if (!_callSignals.TryGetValue(callNumber, out var signal))
        {
            signal = new TaskCompletionSource<RecordedRead>(TaskCreationOptions.RunContinuationsAsynchronously);
            _callSignals.Add(callNumber, signal);
        }

        return signal;
    }

    private sealed class PendingRead
    {
        public PendingRead(RecordedRead record)
        {
            Record = record;
        }

        public RecordedRead Record { get; }

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}

/// <summary>
/// One call to the reader: its 1-based number, the token it received, and how it ended:
/// <see langword="null"/> on success, otherwise the exception it ended with.
/// </summary>
[SuppressMessage(
    "Design",
    "CA1068:CancellationToken parameters must come last",
    Justification = "A record of what a reader call received, not a cancellable operation; the field order is the PR 7a plan's fixture signature.")]
internal sealed record RecordedRead(int Number, CancellationToken Token, Task<Exception?> Completion);

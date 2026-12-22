using Microsoft.Extensions.Time.Testing;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// The session host's registered <see cref="TimeProvider"/>: a <see cref="FakeTimeProvider"/>'s
/// clock and timers, plus one-shot triggers that let a test act on one particular clock read
/// without a seam in <c>src/</c>.
/// </summary>
/// <remarks>
/// A test reads the time from <see cref="Clock"/> directly, which takes no trigger; only a read
/// through this provider, which is what the code under test makes, can take one.
/// </remarks>
internal sealed class SessionTimeProvider : TimeProvider
{
    private readonly Lock _gate = new();
    private readonly List<RecordedClockRead> _recordedReads = [];
    private readonly List<BlockedClockRead> _blockedReads = [];
    private TimeSpan? _advanceOnNextRead;
    private (Lock ProviderLock, BlockedClockRead Read)? _blockNextReadUnder;
    private (Lock ProviderLock, TimeSpan By)? _advanceOnNextReadUnder;
    private Lock? _recordReadsUnder;
    private (DateTimeOffset DueAt, TaskCompletionSource Registered)? _observeTimerDueAt;
    private int _sequence;

    public SessionTimeProvider(FakeTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        Clock = clock;
    }

    public FakeTimeProvider Clock { get; }

    public override long TimestampFrequency => Clock.TimestampFrequency;

    public override TimeZoneInfo LocalTimeZone => Clock.LocalTimeZone;

    /// <summary>Every read recorded under <see cref="RecordReadsUnder"/>, in call order.</summary>
    public IReadOnlyList<RecordedClockRead> RecordedReads
    {
        get
        {
            lock (_gate)
            {
                return [.. _recordedReads];
            }
        }
    }

    /// <summary>
    /// Runs the armed action that applies to this call, then reads <see cref="Clock"/>. A blocked
    /// read blocks first, then advances, then reads.
    /// </summary>
    public override DateTimeOffset GetUtcNow()
    {
        var advance = TimeSpan.Zero;
        BlockedClockRead? block = null;

        lock (_gate)
        {
            if (_advanceOnNextRead is { } anyThread)
            {
                advance += anyThread;
                _advanceOnNextRead = null;
            }

            if (_recordReadsUnder is { } recording && recording.IsHeldByCurrentThread)
            {
                _recordedReads.Add(new RecordedClockRead(++_sequence, Environment.CurrentManagedThreadId));
            }

            if (_blockNextReadUnder is { } blocking && blocking.ProviderLock.IsHeldByCurrentThread)
            {
                block = blocking.Read;
                _blockNextReadUnder = null;
                _blockedReads.Add(block);
            }

            if (_advanceOnNextReadUnder is { } advancing && advancing.ProviderLock.IsHeldByCurrentThread)
            {
                advance += advancing.By;
                _advanceOnNextReadUnder = null;
            }
        }

        block?.Block();

        if (advance > TimeSpan.Zero)
        {
            Clock.Advance(advance);
        }

        return Clock.GetUtcNow();
    }

    public override long GetTimestamp() => Clock.GetTimestamp();

    /// <summary>
    /// The <see cref="Clock"/>'s timers, so that advancing it fires them. A one-shot timer that an
    /// armed <see cref="ObserveTimerDueAt"/> matches completes that observation once it is created.
    /// </summary>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = Clock.CreateTimer(callback, state, dueTime, period);

        if (period == Timeout.InfiniteTimeSpan && IsObservingATimer())
        {
            // Read from Clock directly, so no trigger is taken, and outside _gate: the read can run
            // due timers' callbacks.
            CompleteTheObservation(Clock.GetUtcNow() + dueTime);
        }

        return timer;
    }

    /// <summary>
    /// The returned task completes once the first one-shot timer created after this call, whose due
    /// instant, <see cref="Clock"/>'s time when it is created plus its due time, is
    /// <paramref name="dueAt"/>, has been created. One observation is armed at a time; a later call
    /// replaces it, and <see cref="Disarm"/> clears it without completing it.
    /// </summary>
    /// <remarks>
    /// The task's continuations run asynchronously, so none runs inside the timer's creator's call.
    /// </remarks>
    public Task ObserveTimerDueAt(DateTimeOffset dueAt)
    {
        var registered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        lock (_gate)
        {
            _observeTimerDueAt = (dueAt, registered);
        }

        return registered.Task;
    }

    /// <summary>
    /// The next <see cref="GetUtcNow"/> call, from any thread, first advances <see cref="Clock"/>.
    /// </summary>
    public void AdvanceOnNextRead(TimeSpan by)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(by, TimeSpan.Zero);

        lock (_gate)
        {
            _advanceOnNextRead = by;
        }
    }

    /// <summary>
    /// The next <see cref="GetUtcNow"/> call made while the calling thread holds
    /// <paramref name="providerLock"/> blocks until the returned read is released.
    /// </summary>
    public BlockedClockRead BlockNextReadUnder(Lock providerLock)
    {
        var read = new BlockedClockRead();

        lock (_gate)
        {
            _blockNextReadUnder = (providerLock, read);
        }

        return read;
    }

    /// <summary>
    /// The next <see cref="GetUtcNow"/> call made while the calling thread holds
    /// <paramref name="providerLock"/> first advances <see cref="Clock"/>.
    /// </summary>
    public void AdvanceOnNextReadUnder(Lock providerLock, TimeSpan by)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(by, TimeSpan.Zero);

        lock (_gate)
        {
            _advanceOnNextReadUnder = (providerLock, by);
        }
    }

    /// <summary>
    /// From now on, records each <see cref="GetUtcNow"/> call made while the calling thread holds
    /// <paramref name="providerLock"/>. Starts a new recording.
    /// </summary>
    public void RecordReadsUnder(Lock providerLock)
    {
        lock (_gate)
        {
            _recordReadsUnder = providerLock;
            _recordedReads.Clear();
            _sequence = 0;
        }
    }

    /// <summary>
    /// Releases any read already blocked, clears every armed action and stops recording. The reads
    /// recorded so far stay readable. An armed timer observation is cleared without being completed.
    /// </summary>
    /// <remarks>
    /// The armed actions are cleared in the same critical section that collects the reads to
    /// release, so no read can take a trigger between the two; an armed block that no read has taken
    /// yet is released too.
    /// </remarks>
    public void Disarm()
    {
        List<BlockedClockRead> toRelease;

        lock (_gate)
        {
            toRelease = [.. _blockedReads];

            if (_blockNextReadUnder is { } armed)
            {
                toRelease.Add(armed.Read);
            }

            _blockedReads.Clear();
            _advanceOnNextRead = null;
            _blockNextReadUnder = null;
            _advanceOnNextReadUnder = null;
            _recordReadsUnder = null;
            _observeTimerDueAt = null;
        }

        foreach (var read in toRelease)
        {
            read.Release();
        }
    }

    private bool IsObservingATimer()
    {
        lock (_gate)
        {
            return _observeTimerDueAt is not null;
        }
    }

    /// <summary>
    /// Takes the armed observation if it is for <paramref name="dueInstant"/>, and completes it
    /// outside <c>_gate</c>.
    /// </summary>
    private void CompleteTheObservation(DateTimeOffset dueInstant)
    {
        TaskCompletionSource? registered = null;

        lock (_gate)
        {
            if (_observeTimerDueAt is { } observing && observing.DueAt == dueInstant)
            {
                registered = observing.Registered;
                _observeTimerDueAt = null;
            }
        }

        registered?.TrySetResult();
    }
}

/// <summary>
/// A clock read that blocks, while its thread holds the provider's lock, until it is released.
/// </summary>
internal sealed class BlockedClockRead
{
    private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _readingThreadId;

    /// <summary>Completes once a thread holding the lock is blocked in the read.</summary>
    public Task Entered => _entered.Task;

    /// <summary>The managed id of the thread blocked in the read; 0 until <see cref="Entered"/>.</summary>
    public int ReadingThreadId => Volatile.Read(ref _readingThreadId);

    /// <summary>Lets the blocked read continue. Idempotent.</summary>
    public void Release() => _released.TrySetResult();

    internal void Block()
    {
        Volatile.Write(ref _readingThreadId, Environment.CurrentManagedThreadId);
        _entered.TrySetResult();
        _released.Task.Wait();
    }
}

/// <summary>A clock read made under the provider's lock, numbered in call order.</summary>
internal sealed record RecordedClockRead(int Sequence, int ManagedThreadId);

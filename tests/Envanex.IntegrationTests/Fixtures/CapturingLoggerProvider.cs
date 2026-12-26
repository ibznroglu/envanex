using Microsoft.Extensions.Logging;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// A logger provider that keeps every record it is given, so a test can assert an EventId, a level
/// and what a message carries, and can wait for a record that another thread writes.
/// </summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);

    private readonly Lock _gate = new();
    private readonly List<CapturedLog> _records = [];
    private readonly List<Waiter> _waiters = [];

    /// <summary>A snapshot of every record so far.</summary>
    public IReadOnlyList<CapturedLog> Records
    {
        get
        {
            lock (_gate)
            {
                return [.. _records];
            }
        }
    }

    public IReadOnlyList<CapturedLog> WithEventId(int eventId)
    {
        lock (_gate)
        {
            return [.. _records.Where(record => record.EventId.Id == eventId)];
        }
    }

    /// <summary>
    /// Completes when a record with <paramref name="eventId"/> exists whose message carries
    /// <paramref name="userId"/>, if one is given, already or later. Fails after a real-time bound of 10 s.
    /// </summary>
    public async Task<CapturedLog> WaitForAsync(int eventId, Guid? userId = null)
    {
        Task<CapturedLog> found;

        lock (_gate)
        {
            var existing = _records.FirstOrDefault(record => Matches(record, eventId, userId));

            if (existing is not null)
            {
                return existing;
            }

            var waiter = new Waiter(eventId, userId);
            _waiters.Add(waiter);
            found = waiter.Found.Task;
        }

        try
        {
            return await found.WaitAsync(RealTimeBound);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException(
                $"No record with EventId {eventId} for user {userId?.ToString() ?? "(any)"} within {RealTimeBound.TotalSeconds} s.",
                exception);
        }
    }

    /// <summary>Drops every record and every pending wait.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _records.Clear();
            _waiters.Clear();
        }
    }

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this, categoryName);

    public void Dispose()
    {
    }

    private static bool Matches(CapturedLog record, int eventId, Guid? userId)
        => record.EventId.Id == eventId
            && (userId is null || record.Message.Contains(userId.Value.ToString(), StringComparison.OrdinalIgnoreCase));

    private void Add(CapturedLog record)
    {
        List<Waiter> satisfied;

        lock (_gate)
        {
            _records.Add(record);

            satisfied = _waiters.Where(waiter => Matches(record, waiter.EventId, waiter.UserId)).ToList();

            foreach (var waiter in satisfied)
            {
                _waiters.Remove(waiter);
            }
        }

        foreach (var waiter in satisfied)
        {
            waiter.Found.TrySetResult(record);
        }
    }

    private sealed class Waiter
    {
        public Waiter(int eventId, Guid? userId)
        {
            EventId = eventId;
            UserId = userId;
        }

        public int EventId { get; }

        public Guid? UserId { get; }

        public TaskCompletionSource<CapturedLog> Found { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class CapturingLogger : ILogger
    {
        private readonly CapturingLoggerProvider _provider;
        private readonly string _category;

        public CapturingLogger(CapturingLoggerProvider provider, string category)
        {
            _provider = provider;
            _category = category;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);

            _provider.Add(new CapturedLog(_category, logLevel, eventId, formatter(state, exception), exception));
        }
    }
}

/// <summary>One log record, as the provider received it.</summary>
internal sealed record CapturedLog(string Category, LogLevel Level, EventId EventId, string Message, Exception? Exception);

using System.Runtime.ExceptionServices;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;

namespace Envanex.Web.Authentication;

/// <summary>
/// The circuit's and static rendering's authentication state, and the circuit's session check: the
/// one write point for that state, re-checked against the store on a clock anchored to the session's
/// last validation rather than to the time the state was set.
/// </summary>
/// <remarks>
/// Every write takes one lock: a state set, from static rendering and, by reading of the framework
/// source, from the circuit host on a circuit's start, reconnect and resume; every verdict a run
/// applies; and a run's sign-out when its wait or its check throws. A set that publishes an
/// authenticated principal starts a run for it, anchored at the principal's <c>ValidatedAt</c>; the run
/// checks the session when it falls due, signs the circuit out on any verdict but a
/// <see cref="SessionVerdict.Valid"/> applied in time, and signs it out at its absolute lifetime
/// without waiting for a check in flight. A run writes only while the state it was started for is still
/// the current one and the provider is not disposed, so a late result never overwrites a newer state.
/// <para>
/// A lockout from failed sign-ins ends no session: the check does not read it.
/// </para>
/// </remarks>
internal sealed partial class RevalidatingIdentityAuthenticationStateProvider
    : AuthenticationStateProvider, IHostEnvironmentAuthenticationStateProvider, IDisposable
{
    // ServerAuthenticationStateProvider's own message, so that a read before any set fails the same way.
    private const string NoStateMessage =
        "Do not call GetAuthenticationStateAsync outside of the DI scope for a Razor component. Typically, this means "
        + "you can call it only within a Razor component or inside another DI service that is resolved for a Razor "
        + "component.";

    private readonly SessionVerdictService _verdicts;
    private readonly EnvanexSessionOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RevalidatingIdentityAuthenticationStateProvider> _logger;

    // The class's one System.Threading.Lock: every write, every delivery step, Dispose and every read
    // take it. It is used only through the lock statement, so no await can sit inside it.
    private readonly Lock _lock = new();

    // Guarded by _lock.
    private Task<AuthenticationState>? _state;
    private long _generation;
    private long _raisedGeneration;
    private bool _delivering;
    private bool _disposed;
    private RunHandle? _currentRun;

    // Not guarded: see CurrentRun.
    private Task _currentRunTask = Task.CompletedTask;

    public RevalidatingIdentityAuthenticationStateProvider(
        SessionVerdictService verdicts,
        IOptions<EnvanexSessionOptions> options,
        TimeProvider timeProvider,
        ILogger<RevalidatingIdentityAuthenticationStateProvider> logger)
    {
        ArgumentNullException.ThrowIfNull(options);

        _verdicts = verdicts;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private enum WriteOutcome
    {
        Published,
        Applied,
        SignedOut,
        DiscardedAsSuperseded,
        DiscardedAsDisposed,
    }

    private enum StateKind
    {
        Pending,
        Faulted,
        Canceled,
        Unauthenticated,
        Authenticated,
    }

    private enum StateFailure
    {
        StateTaskFaulted,
        StateTaskCanceled,
        SubscriberThrew,
        CheckThrew,
    }

    /// <summary>
    /// What the last store left: a state set stores, after its lock and before it delivers, the task of
    /// the run it started, or a completed task when it started none; a run's own sign-out write stores a
    /// completed task at the same point; nothing else stores. While the stores land in the order of
    /// their writes, this is the current state's run task, or a completed task when it has none.
    /// </summary>
    /// <remarks>
    /// For the integration tests only: it gives a test a completion point to await, where it would
    /// otherwise have only elapsed time. No production code reads it.
    /// </remarks>
    internal Task CurrentRun => Volatile.Read(ref _currentRunTask);

    /// <summary>The current state, read under the lock.</summary>
    /// <exception cref="InvalidOperationException">No state has been set yet.</exception>
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        Task<AuthenticationState>? state;

        lock (_lock)
        {
            state = _state;
        }

        return state ?? throw new InvalidOperationException(NoStateMessage);
    }

    /// <summary>
    /// Sets the state, through the one write point. A task that is still pending, faulted or cancelled
    /// at the set, and an authenticated principal that fails its local check, are published as
    /// anonymous instead; an authenticated principal published as given starts a run.
    /// </summary>
    public void SetAuthenticationState(Task<AuthenticationState> authenticationStateTask)
    {
        ArgumentNullException.ThrowIfNull(authenticationStateTask);

        _ = Write(WriteRequest.ForStateSet(authenticationStateTask));
    }

    /// <summary>
    /// Cancels the current run and stops any later set from starting one. The state and its
    /// generation stay as they are, and nothing is raised.
    /// </summary>
    public void Dispose()
    {
        RunHandle? taken;

        lock (_lock)
        {
            _disposed = true;
            taken = _currentRun;
            _currentRun = null;
        }

        // Taking the run's source out of the field made this call its owner.
        if (taken is not null)
        {
            taken.Source.Cancel();
            DisposeWhenTheRunEnds(taken);
        }
    }

    private static Task<AuthenticationState> NewAnonymousState()
        => Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

    private static Guid? ReadableUserId(SessionPrincipal session)
        => session.UserId == Guid.Empty ? null : session.UserId;

    /// <summary>
    /// Disposes a source that a write or <see cref="Dispose"/> took from its run, once that run has
    /// completed its handle: never inside <c>Cancel</c>, and never while the run may still use the
    /// token.
    /// </summary>
    private static void DisposeWhenTheRunEnds(RunHandle handle)
        => _ = handle.Completion.Task.ContinueWith(
            static (_, source) => ((CancellationTokenSource)source!).Dispose(),
            handle.Source,
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);

    /// <summary>
    /// The one write point. Inside the lock: for a run's write, the generation compare and the disposed
    /// flag, either of which discards it; for a state set, the disposed flag, which decides only
    /// whether a run may start; then one clock read, the decision, and the field writes. After the
    /// lock, in this order: cancel the superseded run's source and hand its disposal to that run's
    /// end; start the new run; store into <see cref="CurrentRun"/>; deliver; log.
    /// </summary>
    /// <exception cref="Exception">
    /// A subscriber's exception, rethrown once this write's delivery has raised the newest state;
    /// an <see cref="AggregateException"/> when subscribers threw more than once.
    /// </exception>
    private WriteOutcome Write(WriteRequest request)
    {
        // A state set's task is read once, here: what it completes with later is never applied.
        var set = request.Run is null ? StateSet.Read(request.State!) : default;

        WriteOutcome outcome;
        RunHandle? superseded = null;
        Run? started = null;
        var delivers = false;
        Guid? signedOutUser = null;
        SessionVerdict? signedOutWith = null;

        lock (_lock)
        {
            if (request.Run is { } run)
            {
                if (run.Generation != _generation)
                {
                    outcome = WriteOutcome.DiscardedAsSuperseded;
                }
                else if (_disposed)
                {
                    outcome = WriteOutcome.DiscardedAsDisposed;
                }
                else
                {
                    var now = _timeProvider.GetUtcNow();

                    if (request.Verdict == SessionVerdict.Valid && now < request.ApplyBefore)
                    {
                        outcome = WriteOutcome.Applied;
                    }
                    else
                    {
                        signedOutUser = run.Session.UserId;
                        signedOutWith = request.Verdict switch
                        {
                            SessionVerdict.Valid when now >= run.Cap => SessionVerdict.LifetimeExceeded,
                            SessionVerdict.Valid => SessionVerdict.DeadlineExceeded,
                            _ => request.Verdict,
                        };

                        // The generation is current and the provider not disposed, so the field holds
                        // this run's own handle. Taking it makes the run its owner.
                        _currentRun = null;
                        run.Handle.TakenByItsRun = true;

                        delivers = PublishUnderLock(NewAnonymousState());
                        outcome = WriteOutcome.SignedOut;
                    }
                }
            }
            else
            {
                var mayStartARun = !_disposed;
                var now = _timeProvider.GetUtcNow();
                var published = set.StateTask;
                SessionPrincipal session = default;
                var startsARun = false;

                switch (set.Kind)
                {
                    case StateKind.Pending:
                        published = NewAnonymousState();
                        signedOutWith = SessionVerdict.PrincipalUnreadable;
                        break;

                    case StateKind.Faulted:
                    case StateKind.Canceled:
                        published = NewAnonymousState();
                        break;

                    case StateKind.Authenticated:
                        // Pure: no clock read and no I/O of its own. It judges the principal at this
                        // write's one clock read, with the claim types the verdict service holds.
                        var local = _verdicts.CheckLocally(set.Principal!, now, out session);

                        if (local == SessionVerdict.Valid
                            && now >= SessionTimes.LatestVerdictAt(session.Times.ValidatedAt, _options))
                        {
                            local = SessionVerdict.DeadlineExceeded;
                        }

                        if (local == SessionVerdict.Valid)
                        {
                            startsARun = true;
                        }
                        else
                        {
                            published = NewAnonymousState();
                            signedOutUser = ReadableUserId(session);
                            signedOutWith = local;
                        }

                        break;

                    case StateKind.Unauthenticated:
                    default:
                        break;
                }

                superseded = _currentRun;
                _currentRun = null;

                delivers = PublishUnderLock(published);

                if (startsARun && mayStartARun)
                {
                    var handle = new RunHandle();
                    _currentRun = handle;
                    started = new Run(set.Principal!, session, session.Times.EndsAt(_options), _generation, handle);
                }

                outcome = WriteOutcome.Published;
            }
        }

        // Taking a superseded run's source out of the field made this write its owner.
        if (superseded is not null)
        {
            superseded.Source.Cancel();
            DisposeWhenTheRunEnds(superseded);
        }

        // Runs inline up to its first await.
        var runTask = started is null ? Task.CompletedTask : RunAsync(started);

        if (outcome is WriteOutcome.Published or WriteOutcome.SignedOut)
        {
            Volatile.Write(ref _currentRunTask, runTask);
        }

        try
        {
            if (delivers)
            {
                Deliver();
            }
        }
        finally
        {
            switch (outcome)
            {
                case WriteOutcome.DiscardedAsSuperseded:
                    LogDiscardedAsSuperseded(request.Run!.Session.UserId);
                    break;

                case WriteOutcome.DiscardedAsDisposed:
                    LogDiscardedAsDisposed(request.Run!.Session.UserId);
                    break;

                default:
                    if (signedOutWith is { } verdict)
                    {
                        LogSignedOut(signedOutUser, verdict);
                    }

                    if (set.Failure is { } failure)
                    {
                        LogStateFailed(userId: null, failure, set.Exception);
                    }

                    break;
            }
        }

        return outcome;
    }

    /// <summary>
    /// Inside the lock: the state and its generation move together, and the write takes the delivery
    /// role when no delivery is in progress.
    /// </summary>
    /// <returns><see langword="true"/> when this write is the deliverer.</returns>
    private bool PublishUnderLock(Task<AuthenticationState> state)
    {
        _generation++;
        _state = state;

        if (_delivering)
        {
            return false;
        }

        _delivering = true;
        return true;
    }

    /// <summary>
    /// The deliverer's loop. The check for a newer generation and the release of the delivery role are
    /// one critical section, so a write either lands before it and is raised here, or lands after the
    /// release and delivers itself. A subscriber's exception does not end the loop; it is rethrown once
    /// the role is released.
    /// </summary>
    private void Deliver()
    {
        List<Exception>? failures = null;

        while (true)
        {
            Task<AuthenticationState> state;

            lock (_lock)
            {
                if (_raisedGeneration == _generation)
                {
                    _delivering = false;
                    break;
                }

                _raisedGeneration = _generation;
                state = _state!;
            }

            try
            {
                NotifyAuthenticationStateChanged(state);
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }
        }

        if (failures is null)
        {
            return;
        }

        if (failures.Count == 1)
        {
            ExceptionDispatchInfo.Throw(failures[0]);
        }

        throw new AggregateException(failures);
    }

    /// <summary>
    /// One generation's revalidation, anchored at its principal's <c>ValidatedAt</c>. Never faults: its
    /// own cancellation ends it quietly, a wait or a check that throws signs the circuit out and is
    /// logged, and a subscriber's exception from its own delivery is logged.
    /// </summary>
    private async Task RunAsync(Run run)
    {
        // Taken at the start. The source may be cancelled from here on, but it is disposed only after
        // the finally below has completed the handle.
        var token = run.Handle.Source.Token;

        try
        {
            var anchor = run.Session.Times.ValidatedAt;

            while (true)
            {
                SessionVerdict verdict;
                DateTimeOffset applyBefore;
                var nextAnchor = anchor;
                var dueAt = SessionTimes.DueAt(anchor, _options);

                if (dueAt >= run.Cap)
                {
                    // No check falls before the cap: the circuit is signed out there, with no read.
                    await WaitUntilAsync(run.Cap, token);

                    verdict = SessionVerdict.LifetimeExceeded;
                    applyBefore = run.Cap;
                }
                else
                {
                    await WaitUntilAsync(dueAt, token);

                    // The check's ApplyBefore is min(anchor + interval + deadline, cap): no set moves it.
                    var check = await _verdicts.CheckAsync(
                        run.Principal, SessionTimes.LatestVerdictAt(anchor, _options), token);

                    // From here to the write's lock no token is consulted: a verdict, once returned,
                    // reaches the generation compare.
                    verdict = check.Verdict;
                    applyBefore = check.ApplyBefore;
                    nextAnchor = check.ValidatedAt;
                }

                if (Write(WriteRequest.ForVerdict(run, verdict, applyBefore)) != WriteOutcome.Applied)
                {
                    return;
                }

                anchor = nextAnchor;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded or disposed: no state change and no error.
        }
        catch (Exception exception) when (run.Handle.TakenByItsRun)
        {
            // A subscriber's exception, rethrown to this run after its own sign-out's delivery.
            LogRunFailed(run, StateFailure.SubscriberThrew, exception);
        }
        catch (Exception exception)
        {
            // The wait or the check threw, so no verdict came and no later check will.
            SignOutAfterAFailedCheck(run, exception);
        }
        finally
        {
            // The run disposes its source only when its own sign-out took it; any other owner waits for
            // the handle below.
            if (run.Handle.TakenByItsRun)
            {
                run.Handle.Source.Dispose();
            }

            run.Handle.Completion.TrySetResult();
        }
    }

    /// <summary>
    /// Waits until <paramref name="instant"/>, computed from that absolute instant now; no wait when it
    /// has passed.
    /// </summary>
    private Task WaitUntilAsync(DateTimeOffset instant, CancellationToken token)
    {
        var remaining = instant - _timeProvider.GetUtcNow();

        return remaining > TimeSpan.Zero ? Task.Delay(remaining, _timeProvider, token) : Task.CompletedTask;
    }

    /// <summary>
    /// Fails closed for a run whose wait or check threw: signs the circuit out through the one write
    /// point, which still discards the write when the run is superseded or the provider disposed. The
    /// Error 3201 that follows is this sign-out's record; it has no verdict to log.
    /// </summary>
    private void SignOutAfterAFailedCheck(Run run, Exception exception)
    {
        try
        {
            _ = Write(WriteRequest.ForFailedCheck(run));
        }
        catch (Exception subscriberException)
        {
            LogRunFailed(run, StateFailure.SubscriberThrew, subscriberException);
        }

        LogRunFailed(run, StateFailure.CheckThrew, exception);
    }

    /// <summary>
    /// Records how a run failed. The state is settled by now, so a log that throws, which may be what
    /// failed the check, is ignored: there is nowhere left to report it, and a run never faults.
    /// </summary>
    private void LogRunFailed(Run run, StateFailure failure, Exception exception)
    {
        try
        {
            LogStateFailed(run.Session.UserId, failure, exception);
        }
        catch (Exception)
        {
            // Ignored on purpose; see the summary.
        }
    }

    // Logs carry the user id and nothing else about the user; the id is null when the state carries
    // none that can be read.
    [LoggerMessage(
        EventId = 3201,
        Level = LogLevel.Error,
        Message = "Circuit authentication state for user {UserId} failed: {Failure}")]
    private partial void LogStateFailed(Guid? userId, StateFailure failure, Exception? exception);

    [LoggerMessage(
        EventId = 3202,
        Level = LogLevel.Information,
        Message = "Circuit session for user {UserId} signed out: {Verdict}")]
    private partial void LogSignedOut(Guid? userId, SessionVerdict verdict);

    [LoggerMessage(
        EventId = 3204,
        Level = LogLevel.Information,
        Message = "Circuit session verdict for user {UserId} discarded: superseded")]
    private partial void LogDiscardedAsSuperseded(Guid userId);

    [LoggerMessage(
        EventId = 3205,
        Level = LogLevel.Information,
        Message = "Circuit session verdict for user {UserId} discarded: provider disposed")]
    private partial void LogDiscardedAsDisposed(Guid userId);

    /// <summary>
    /// What one write asks for: a state set, a verdict that a run applies, or the sign-out of a run
    /// whose check threw, which carries no verdict.
    /// </summary>
    private readonly struct WriteRequest
    {
        private WriteRequest(Task<AuthenticationState>? state, Run? run, SessionVerdict? verdict, DateTimeOffset applyBefore)
        {
            State = state;
            Run = run;
            Verdict = verdict;
            ApplyBefore = applyBefore;
        }

        public Task<AuthenticationState>? State { get; }

        public Run? Run { get; }

        public SessionVerdict? Verdict { get; }

        public DateTimeOffset ApplyBefore { get; }

        public static WriteRequest ForStateSet(Task<AuthenticationState> state) => new(state, null, null, default);

        public static WriteRequest ForVerdict(Run run, SessionVerdict verdict, DateTimeOffset applyBefore)
            => new(null, run, verdict, applyBefore);

        public static WriteRequest ForFailedCheck(Run run) => new(null, run, null, default);
    }

    /// <summary>A state set's task, as it was at the set.</summary>
    private readonly struct StateSet
    {
        private StateSet(Task<AuthenticationState> task, StateKind kind, ClaimsPrincipal? principal, StateFailure? failure, Exception? exception)
        {
            StateTask = task;
            Kind = kind;
            Principal = principal;
            Failure = failure;
            Exception = exception;
        }

        public Task<AuthenticationState> StateTask { get; }

        public StateKind Kind { get; }

        public ClaimsPrincipal? Principal { get; }

        public StateFailure? Failure { get; }

        public Exception? Exception { get; }

        public static StateSet Read(Task<AuthenticationState> task)
        {
            if (!task.IsCompleted)
            {
                return new StateSet(task, StateKind.Pending, null, null, null);
            }

            if (task.IsFaulted)
            {
                // As await would surface it: the exception itself when there is one.
                var exception = task.Exception!;
                var single = exception.InnerExceptions.Count == 1 ? exception.InnerException : exception;

                return new StateSet(task, StateKind.Faulted, null, StateFailure.StateTaskFaulted, single);
            }

            if (task.IsCanceled)
            {
                return new StateSet(task, StateKind.Canceled, null, StateFailure.StateTaskCanceled, new TaskCanceledException(task));
            }

            var principal = task.Result.User;
            var kind = principal.Identity?.IsAuthenticated == true ? StateKind.Authenticated : StateKind.Unauthenticated;

            return new StateSet(task, kind, principal, null, null);
        }
    }

    /// <summary>One generation's run: what it checks, and the handle its write created for it.</summary>
    private sealed class Run
    {
        public Run(ClaimsPrincipal principal, SessionPrincipal session, DateTimeOffset cap, long generation, RunHandle handle)
        {
            Principal = principal;
            Session = session;
            Cap = cap;
            Generation = generation;
            Handle = handle;
        }

        public ClaimsPrincipal Principal { get; }

        public SessionPrincipal Session { get; }

        public DateTimeOffset Cap { get; }

        public long Generation { get; }

        public RunHandle Handle { get; }
    }

    /// <summary>
    /// A run's cancellation source and completion handle, created together inside the write that
    /// starts the run. The source leaves the current-run field once, inside the lock, and the party
    /// that takes it owns it from then on.
    /// </summary>
    private sealed class RunHandle
    {
        public CancellationTokenSource Source { get; } = new();

        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Written inside the lock by the run's own sign-out write; read by the run afterwards.
        public bool TakenByItsRun { get; set; }
    }
}

using System.Security.Claims;
using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Envanex.Web.Authentication;

/// <summary>
/// The one session verdict, shared by the cookie and the circuit: the user still exists, its
/// security stamp and its role set are the ones the principal was issued with, and the session is
/// inside its absolute lifetime.
/// </summary>
/// <remarks>
/// Whatever the store does becomes a verdict, and every verdict but a Valid ends the session: a store
/// that fails or does not answer in time ends it as surely as a revocation does. Two things leave a
/// check as an exception instead: the caller's own cancellation, and a fault in the check itself, such
/// as a log record that cannot be written. No caller takes that fault for a valid session: the
/// cookie's request fails, and the circuit is signed out. Lockout is deliberately not read: a lockout
/// from failed sign-ins ends no session.
/// <para>
/// A check reads the clock at its start and at the registration of its deadline, and never after
/// the store answers: whoever applies the verdict reads the time and compares it with
/// <see cref="SessionCheck.ApplyBefore"/>.
/// </para>
/// </remarks>
internal sealed partial class SessionVerdictService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ClaimsIdentityOptions _claimTypes;
    private readonly EnvanexSessionOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SessionVerdictService> _logger;

    public SessionVerdictService(
        IServiceScopeFactory scopeFactory,
        IOptions<IdentityOptions> identityOptions,
        IOptions<EnvanexSessionOptions> sessionOptions,
        TimeProvider timeProvider,
        ILogger<SessionVerdictService> logger)
    {
        ArgumentNullException.ThrowIfNull(identityOptions);
        ArgumentNullException.ThrowIfNull(sessionOptions);

        _scopeFactory = scopeFactory;
        _claimTypes = identityOptions.Value.ClaimsIdentity;
        _options = sessionOptions.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// The part of the verdict that needs neither the store nor a clock read of its own:
    /// <see cref="SessionVerdict.PrincipalUnreadable"/>, <see cref="SessionVerdict.LifetimeExceeded"/>
    /// or <see cref="SessionVerdict.Valid"/>.
    /// </summary>
    /// <param name="principal">The principal to judge.</param>
    /// <param name="now">The instant to judge it at, read by the caller.</param>
    /// <param name="session">What was read from the principal; default when nothing was.</param>
    public SessionVerdict CheckLocally(ClaimsPrincipal principal, DateTimeOffset now, out SessionPrincipal session)
    {
        ArgumentNullException.ThrowIfNull(principal);

        // A session time later than now is no session this host issued: unreadable, not merely
        // early.
        if (!SessionPrincipal.TryRead(principal, _claimTypes, out session)
            || session.Times.StartedAt > now
            || session.Times.ValidatedAt > now)
        {
            return SessionVerdict.PrincipalUnreadable;
        }

        return now >= session.Times.EndsAt(_options) ? SessionVerdict.LifetimeExceeded : SessionVerdict.Valid;
    }

    /// <summary>
    /// Checks the principal against the store under one absolute deadline.
    /// </summary>
    /// <param name="principal">The principal to judge.</param>
    /// <param name="latestVerdictAt">
    /// The circuit's anchored latest verdict moment; <see langword="null"/> for the cookie, whose
    /// deadline is the check's start plus <c>ValidationDeadline</c>. Either way the cap comes first
    /// when it is earlier.
    /// </param>
    /// <param name="cancellationToken">The caller's token: the request's, or the circuit run's.</param>
    /// <exception cref="OperationCanceledException">
    /// Only when <paramref name="cancellationToken"/> itself is cancelled. A fault in the check itself,
    /// such as a log record that cannot be written, leaves as its own exception; all else is a verdict.
    /// </exception>
    public async Task<SessionCheck> CheckAsync(
        ClaimsPrincipal principal,
        DateTimeOffset? latestVerdictAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);

        // The first act: the check's start. ValidatedAt is this instant floored, whatever the
        // verdict, so a Valid can never stamp a validation later than the read that produced it.
        var checkStart = _timeProvider.GetUtcNow();
        var validatedAt = SessionTimes.FloorToSecond(checkStart);

        var local = CheckLocally(principal, checkStart, out var session);

        if (local == SessionVerdict.PrincipalUnreadable)
        {
            // No readable session, so no cap and no deadline: there is no window to apply anything in.
            return new SessionCheck(local, validatedAt, checkStart);
        }

        var cap = session.Times.EndsAt(_options);
        var deadline = latestVerdictAt ?? checkStart + _options.ValidationDeadline;
        var applyBeforeIsCap = cap <= deadline;
        var applyBefore = applyBeforeIsCap ? cap : deadline;

        if (local == SessionVerdict.LifetimeExceeded)
        {
            return new SessionCheck(local, validatedAt, applyBefore);
        }

        if (applyBefore <= checkStart)
        {
            // Nothing the store could answer would still be applicable, so it is not asked.
            return new SessionCheck(Expired(applyBeforeIsCap), validatedAt, applyBefore);
        }

        // The timers are registered before the reader is invoked, and the wait is computed from its
        // absolute instant at registration: a clock that moves before or during the reader call
        // shortens the wait rather than losing it.
        var remaining = applyBefore - _timeProvider.GetUtcNow();

        if (remaining <= TimeSpan.Zero)
        {
            return new SessionCheck(Expired(applyBeforeIsCap), validatedAt, applyBefore);
        }

        var deadlineSource = new CancellationTokenSource(remaining, _timeProvider);
        CancellationTokenSource readSource;

        try
        {
            readSource = CancellationTokenSource.CreateLinkedTokenSource(deadlineSource.Token, cancellationToken);
        }
        catch
        {
            deadlineSource.Dispose();
            throw;
        }

        // Taken now: the read disposes both sources when it ends, which may be before the wait.
        var deadlineToken = deadlineSource.Token;
        var readToken = readSource.Token;

        var read = ReadInOwnScopeAsync(session.UserId, deadlineSource, readSource, readToken);

        SessionUserState? state;

        try
        {
            state = await read.WaitAsync(readToken);
        }
        catch (Exception exception)
        {
            // The check may stop waiting before the read ends, so a fault the read raises later is
            // observed here rather than left unobserved.
            ObserveFault(read);

            if (cancellationToken.IsCancellationRequested)
            {
                if (exception is OperationCanceledException)
                {
                    throw;
                }

                throw new OperationCanceledException(
                    "The session check was cancelled by its caller.", exception, cancellationToken);
            }

            // Before the store failure on purpose: a reader that honours its token throws when the
            // deadline cancels it, and that is the deadline, not a failure of the store.
            if (deadlineToken.IsCancellationRequested)
            {
                var expired = Expired(applyBeforeIsCap);
                LogDeadlineExceeded(session.UserId, expired);

                // Classified: no token is consulted from here on, and the verdict record follows.
                LogVerdict(session.UserId, expired);

                return new SessionCheck(expired, validatedAt, applyBefore);
            }

            LogStoreFailed(session.UserId, exception);

            // Classified: no token is consulted from here on, and the verdict record follows.
            LogVerdict(session.UserId, SessionVerdict.StoreFailed);

            return new SessionCheck(SessionVerdict.StoreFailed, validatedAt, applyBefore);
        }

        // From here on no token is consulted: the outcome is fixed once the store has answered, and
        // the record below is written only after it is. Every check that invoked the reader writes
        // that record for a verdict other than Valid, whether the store answered, failed or did not
        // answer in time; the verdicts returned above without a read write none.
        var verdict = Classify(session, state);

        if (verdict != SessionVerdict.Valid)
        {
            LogVerdict(session.UserId, verdict);
        }

        return new SessionCheck(verdict, validatedAt, applyBefore);
    }

    private static SessionVerdict Expired(bool applyBeforeIsCap)
        => applyBeforeIsCap ? SessionVerdict.LifetimeExceeded : SessionVerdict.DeadlineExceeded;

    private static SessionVerdict Classify(SessionPrincipal session, SessionUserState? state)
    {
        if (state is null)
        {
            return SessionVerdict.UserMissing;
        }

        // A null store stamp mismatches: the principal always carries one.
        if (!string.Equals(session.SecurityStamp, state.SecurityStamp, StringComparison.Ordinal))
        {
            return SessionVerdict.StampChanged;
        }

        // Either direction: a role added needs a new sign-in as much as a role removed.
        var issuedRoles = new HashSet<string>(session.Roles, StringComparer.Ordinal);

        return issuedRoles.SetEquals(state.Roles) ? SessionVerdict.Valid : SessionVerdict.RolesChanged;
    }

    private static void ObserveFault(Task task)
        => _ = task.ContinueWith(
            static completed => _ = completed.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    /// <summary>
    /// The read, in a scope of its own. It owns that scope and both sources, and disposes all three
    /// when it ends, so a read the check no longer waits for still has a live context to finish on.
    /// </summary>
    private async Task<SessionUserState?> ReadInOwnScopeAsync(
        Guid userId,
        CancellationTokenSource deadlineSource,
        CancellationTokenSource readSource,
        CancellationToken readToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var reader = scope.ServiceProvider.GetRequiredService<ISessionStateReader>();

            return await reader.ReadAsync(userId, readToken);
        }
        finally
        {
            readSource.Dispose();
            deadlineSource.Dispose();
        }
    }

    // Logs carry the user id and nothing else about the user.
    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Warning,
        Message = "Session check for user {UserId} stopped waiting for the store at its deadline: {Verdict}")]
    private partial void LogDeadlineExceeded(Guid userId, SessionVerdict verdict);

    [LoggerMessage(
        EventId = 3002,
        Level = LogLevel.Error,
        Message = "Session check for user {UserId} could not read the store")]
    private partial void LogStoreFailed(Guid userId, Exception exception);

    [LoggerMessage(
        EventId = 3003,
        Level = LogLevel.Information,
        Message = "Session check for user {UserId} ended with {Verdict}")]
    private partial void LogVerdict(Guid userId, SessionVerdict verdict);
}

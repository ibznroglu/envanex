using System.Data.Common;
using Envanex.Application.Abstractions.Messaging;
using Envanex.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;

namespace Envanex.Web.UseCases;

/// <summary>
/// The one way from a component to a use case. It asks who the user is now and whether that user may do
/// this, runs the use case in a dependency scope of its own, and waits for it no longer than
/// <see cref="Deadline"/>.
/// </summary>
/// <remarks>
/// <para>
/// A circuit lives for hours on one connection, so the endpoint's authorization happens once, at its
/// start. Every call after that is authorized here, against the provider's current state and never
/// against one that a component has kept: <c>RevalidatingIdentityAuthenticationStateProvider</c> turns
/// that state anonymous when a session ends, and the next call is refused.
/// </para>
/// <para>
/// The scope is per call because the circuit's own scope lives as long as the circuit does. With that
/// one, every call of a circuit would share one DbContext, which allows no two calls at a time and keeps
/// what it has read. The scope belongs to the call: a call that is no longer waited for still has a
/// live context to finish on, and disposes of it itself.
/// </para>
/// <para>
/// A database fault is an outcome, because it is expected now and then and the page has a sentence for
/// it. Every other exception is a bug, and the caller gets it. In a call that nobody waits for any more it
/// goes into the log.
/// </para>
/// </remarks>
public sealed partial class UseCaseInvoker
{
    /// <summary>How long a call is waited for. A reader does not look at a loading page for longer.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(15);

    private readonly AuthenticationStateProvider _authenticationState;
    private readonly IAuthorizationService _authorization;
    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UseCaseInvoker> _logger;

    public UseCaseInvoker(
        AuthenticationStateProvider authenticationState,
        IAuthorizationService authorization,
        IServiceScopeFactory scopes,
        TimeProvider timeProvider,
        ILogger<UseCaseInvoker> logger)
    {
        _authenticationState = authenticationState;
        _authorization = authorization;
        _scopes = scopes;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Runs a query for a user who satisfies <see cref="EnvanexPolicies.CanRead"/>. The policy is not a
    /// parameter: a query cannot be run under a weaker one by mistake.
    /// </summary>
    /// <param name="query">The question.</param>
    /// <param name="cancellationToken">
    /// The caller's own token: cancelled when its component goes away or asks something newer.
    /// </param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<UseCaseOutcome<TResponse>> ReadAsync<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken)
        where TQuery : notnull
    {
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();

        var user = (await _authenticationState.GetAuthenticationStateAsync()).User;

        if (!(await _authorization.AuthorizeAsync(user, EnvanexPolicies.CanRead)).Succeeded)
        {
            var isSignedIn = user.Identity?.IsAuthenticated == true;
            LogDenied(typeof(TQuery).Name, isSignedIn);

            return isSignedIn ? UseCaseOutcome<TResponse>.Forbidden : UseCaseOutcome<TResponse>.SignedOut;
        }

        // A call that is left behind has had its token cancelled first, and a cancelled token stays
        // readable after its source is disposed.
        using var deadline = new CancellationTokenSource(Deadline, _timeProvider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token, cancellationToken);

        var call = RunInOwnScopeAsync<TQuery, TResponse>(query, either.Token);

        try
        {
            // The token stops the wait as well, not only the query: a query that does not listen to its
            // token must not hold the page.
            return UseCaseOutcome<TResponse>.From(await call.WaitAsync(either.Token));
        }
        catch (Exception exception)
        {
            // The caller's token before the deadline, and the deadline before the fault: a query that
            // is cancelled may report it as a database error.
            if (cancellationToken.IsCancellationRequested || deadline.IsCancellationRequested)
            {
                LogABugIn(call, typeof(TQuery).Name);
                cancellationToken.ThrowIfCancellationRequested();
                LogDeadlineExceeded(typeof(TQuery).Name, Deadline);

                return UseCaseOutcome<TResponse>.Unavailable;
            }

            if (IsDatabaseFault(exception))
            {
                LogDatabaseFault(typeof(TQuery).Name, exception);

                return UseCaseOutcome<TResponse>.Unavailable;
            }

            throw;
        }
    }

    // EF Core reports a fault as the provider's own DbException, or inside an exception of its own when
    // the fault is one that may pass or came while saving.
    private static bool IsDatabaseFault(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException)
            {
                return true;
            }
        }

        return false;
    }

    // Nobody waits for this call any more, so nobody would hear of a bug in it. What a query ends with
    // because it was stopped is no bug: a cancellation, or a fault that the database reports.
    private void LogABugIn(Task call, string query)
        => _ = call.ContinueWith(
            ended =>
            {
                if (ended.Exception?.InnerException is { } fault && !IsDatabaseFault(fault))
                {
                    LogBugInAnAbandonedCall(query, fault);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    private async Task<Domain.Common.Result<TResponse>> RunInOwnScopeAsync<TQuery, TResponse>(TQuery query, CancellationToken token)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();

        return await handler.HandleAsync(query, token);
    }

    [LoggerMessage(
        EventId = 3301,
        Level = LogLevel.Information,
        Message = "{Query} was refused: the user is not allowed to read (signed in: {IsSignedIn})")]
    private partial void LogDenied(string query, bool isSignedIn);

    [LoggerMessage(
        EventId = 3302,
        Level = LogLevel.Error,
        Message = "{Query} did not end within {Deadline}")]
    private partial void LogDeadlineExceeded(string query, TimeSpan deadline);

    [LoggerMessage(
        EventId = 3303,
        Level = LogLevel.Error,
        Message = "{Query} failed on the database")]
    private partial void LogDatabaseFault(string query, Exception exception);

    [LoggerMessage(
        EventId = 3304,
        Level = LogLevel.Error,
        Message = "{Query} ended in a bug after it had been given up")]
    private partial void LogBugInAnAbandonedCall(string query, Exception exception);
}

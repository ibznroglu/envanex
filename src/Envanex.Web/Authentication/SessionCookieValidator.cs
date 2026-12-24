using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace Envanex.Web.Authentication;

/// <summary>
/// The cookie's session check, once per authentication pass: the principal is judged locally on
/// every request, and against the store on every request that starts at or after its
/// <c>ValidatedAt + RevalidationInterval</c>.
/// </summary>
/// <remarks>
/// Every verdict but Valid rejects the cookie, whatever failure is behind it: a revocation, a store
/// that fails, or a store that does not answer before the deadline; so does a Valid that arrives too
/// late to apply. Two outcomes are not verdicts, and both are passed on as exceptions: the request's
/// own cancellation, and a fault in the check itself, such as a log record that cannot be written.
/// The second fails the request, and it does not reject the cookie. A rejected request carries on
/// anonymous, so the fallback policy answers a page with a redirect to the login page while the
/// anonymous-open endpoints still serve.
/// <para>
/// Lockout is deliberately not read: a lockout from failed sign-ins ends no session.
/// </para>
/// </remarks>
internal sealed partial class SessionCookieValidator
{
    private readonly SessionVerdictService _verdicts;
    private readonly EnvanexSessionOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SessionCookieValidator> _logger;

    public SessionCookieValidator(
        SessionVerdictService verdicts,
        IOptions<EnvanexSessionOptions> options,
        TimeProvider timeProvider,
        ILogger<SessionCookieValidator> logger)
    {
        ArgumentNullException.ThrowIfNull(options);

        _verdicts = verdicts;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// The cookie scheme's <c>OnValidatePrincipal</c>: accepts the principal as it is, accepts it
    /// renewed with the check's start as its new <c>ValidatedAt</c>, or rejects it and clears the
    /// cookie.
    /// </summary>
    /// <exception cref="OperationCanceledException">The request was aborted during the check.</exception>
    public async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Principal is not { } principal)
        {
            // Nothing to judge: the handler answers a missing principal on its own.
            return;
        }

        // One clock read for the local verdict and the due decision. The local check needs no
        // store, so a principal past its cap or carrying no readable session is rejected on every
        // request, due or not.
        var now = _timeProvider.GetUtcNow();
        var local = _verdicts.CheckLocally(principal, now, out var session);

        if (local != SessionVerdict.Valid)
        {
            await RejectAsync(context, ReadableUserId(session), local);
            return;
        }

        if (now < SessionTimes.DueAt(session.Times.ValidatedAt, _options))
        {
            // Not due: no store read and no renewal.
            return;
        }

        // The cookie's deadline is the check's start plus ValidationDeadline, or the cap when that
        // comes first, so an in-flight check stops waiting at the earlier of the two.
        var check = await _verdicts.CheckAsync(principal, latestVerdictAt: null, context.HttpContext.RequestAborted);

        // The check reads no clock after the store answers: the time a verdict is applied at is
        // read here, once, and a Valid is applied only before the check's ApplyBefore.
        var appliedAt = _timeProvider.GetUtcNow();

        if (check.Verdict == SessionVerdict.Valid && appliedAt < check.ApplyBefore)
        {
            // The renewal moves IssuedUtc and ExpiresUtc, so the idle timeout slides; the cap rides
            // on StartedAt, which the renewal keeps.
            context.ReplacePrincipal(new SessionTimes(session.Times.StartedAt, check.ValidatedAt).ApplyTo(principal));
            context.ShouldRenew = true;
            return;
        }

        var verdict = check.Verdict switch
        {
            SessionVerdict.Valid when appliedAt >= session.Times.EndsAt(_options) => SessionVerdict.LifetimeExceeded,
            SessionVerdict.Valid => SessionVerdict.DeadlineExceeded,
            _ => check.Verdict,
        };

        await RejectAsync(context, session.UserId, verdict);
    }

    private static Guid? ReadableUserId(SessionPrincipal session)
        => session.UserId == Guid.Empty ? null : session.UserId;

    private async Task RejectAsync(CookieValidatePrincipalContext context, Guid? userId, SessionVerdict verdict)
    {
        context.RejectPrincipal();

        // Clears the cookie, and stops the handler renewing the ticket it read: a sliding renewal
        // requested before this event would otherwise write the rejected principal back.
        await context.HttpContext.SignOutAsync(EnvanexAuthenticationSchemes.Cookie);

        LogRejected(userId, verdict);
    }

    // Logs carry the user id and nothing else about the user; the id is null when the principal
    // carries none that can be read.
    [LoggerMessage(
        EventId = 3101,
        Level = LogLevel.Information,
        Message = "Cookie session for user {UserId} rejected: {Verdict}")]
    private partial void LogRejected(Guid? userId, SessionVerdict verdict);
}

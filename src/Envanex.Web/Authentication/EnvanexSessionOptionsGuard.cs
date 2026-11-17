using System.Globalization;

namespace Envanex.Web.Authentication;

/// <summary>
/// Fails fast on session settings that cannot describe a working session, naming the offending
/// <c>Auth:Session</c> key, in the shape of the JWT guard.
/// </summary>
internal static class EnvanexSessionOptionsGuard
{
    /// <exception cref="InvalidOperationException">
    /// A value is not positive; <c>ValidationDeadline</c> is not shorter than
    /// <c>RevalidationInterval</c>; <c>RevalidationInterval</c> exceeds <c>IdleTimeout</c>; or
    /// <c>IdleTimeout</c> exceeds <c>AbsoluteLifetime</c>.
    /// </exception>
    public static void ThrowIfInvalid(EnvanexSessionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ThrowIfNotPositive(options.RevalidationInterval, nameof(EnvanexSessionOptions.RevalidationInterval));
        ThrowIfNotPositive(options.ValidationDeadline, nameof(EnvanexSessionOptions.ValidationDeadline));
        ThrowIfNotPositive(options.IdleTimeout, nameof(EnvanexSessionOptions.IdleTimeout));
        ThrowIfNotPositive(options.AbsoluteLifetime, nameof(EnvanexSessionOptions.AbsoluteLifetime));

        // A deadline as long as the interval would let a check still be waiting when the next one
        // falls due.
        if (options.ValidationDeadline >= options.RevalidationInterval)
        {
            throw new InvalidOperationException(
                $"{Key(nameof(EnvanexSessionOptions.ValidationDeadline))} must be shorter than "
                + $"{Key(nameof(EnvanexSessionOptions.RevalidationInterval))}. "
                + $"Deadline: {Format(options.ValidationDeadline)}, interval: {Format(options.RevalidationInterval)}.");
        }

        // The interval has to fit inside the idle timeout: an unused cookie is meant to expire
        // between IdleTimeout - RevalidationInterval and IdleTimeout after its last request.
        if (options.RevalidationInterval > options.IdleTimeout)
        {
            throw new InvalidOperationException(
                $"{Key(nameof(EnvanexSessionOptions.RevalidationInterval))} must not exceed "
                + $"{Key(nameof(EnvanexSessionOptions.IdleTimeout))}. "
                + $"Interval: {Format(options.RevalidationInterval)}, idle timeout: {Format(options.IdleTimeout)}.");
        }

        // An idle window longer than the absolute cap can never be reached.
        if (options.IdleTimeout > options.AbsoluteLifetime)
        {
            throw new InvalidOperationException(
                $"{Key(nameof(EnvanexSessionOptions.IdleTimeout))} must not exceed "
                + $"{Key(nameof(EnvanexSessionOptions.AbsoluteLifetime))}. "
                + $"Idle timeout: {Format(options.IdleTimeout)}, absolute lifetime: {Format(options.AbsoluteLifetime)}.");
        }
    }

    private static void ThrowIfNotPositive(TimeSpan value, string property)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"{Key(property)} must be greater than zero. Configured value: {Format(value)}.");
        }
    }

    private static string Key(string property) => $"{EnvanexSessionOptions.SectionName}:{property}";

    private static string Format(TimeSpan value) => value.ToString("c", CultureInfo.InvariantCulture);
}

using Envanex.Web.Authentication;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// No database. The guard that keeps a host with unusable session settings from starting, and the
/// key each refusal names.
/// </summary>
public sealed class EnvanexSessionOptionsGuardTests
{
    [Fact]
    public void ThrowIfInvalid_WithTheShippedDefaults_ShouldNotThrow()
    {
        Should.NotThrow(() => EnvanexSessionOptionsGuard.ThrowIfInvalid(new EnvanexSessionOptions()));
    }

    [Theory]
    [InlineData(nameof(EnvanexSessionOptions.RevalidationInterval), 0)]
    [InlineData(nameof(EnvanexSessionOptions.RevalidationInterval), -1)]
    [InlineData(nameof(EnvanexSessionOptions.ValidationDeadline), 0)]
    [InlineData(nameof(EnvanexSessionOptions.ValidationDeadline), -1)]
    [InlineData(nameof(EnvanexSessionOptions.IdleTimeout), 0)]
    [InlineData(nameof(EnvanexSessionOptions.IdleTimeout), -1)]
    [InlineData(nameof(EnvanexSessionOptions.AbsoluteLifetime), 0)]
    [InlineData(nameof(EnvanexSessionOptions.AbsoluteLifetime), -1)]
    public void ThrowIfInvalid_WithANonPositiveValue_ShouldThrowNamingTheKey(string property, int seconds)
    {
        var options = new EnvanexSessionOptions();
        var value = TimeSpan.FromSeconds(seconds);

        switch (property)
        {
            case nameof(EnvanexSessionOptions.RevalidationInterval):
                options.RevalidationInterval = value;
                break;
            case nameof(EnvanexSessionOptions.ValidationDeadline):
                options.ValidationDeadline = value;
                break;
            case nameof(EnvanexSessionOptions.IdleTimeout):
                options.IdleTimeout = value;
                break;
            case nameof(EnvanexSessionOptions.AbsoluteLifetime):
                options.AbsoluteLifetime = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(property), property, "Not a session option.");
        }

        var exception = Should.Throw<InvalidOperationException>(() => EnvanexSessionOptionsGuard.ThrowIfInvalid(options));

        exception.Message.ShouldContain($"Auth:Session:{property} must be greater than zero");
    }

    [Fact]
    public void ThrowIfInvalid_WhenTheDeadlineIsNotShorterThanTheInterval_ShouldThrow()
    {
        var equal = new EnvanexSessionOptions();
        equal.ValidationDeadline = equal.RevalidationInterval;

        var longer = new EnvanexSessionOptions();
        longer.ValidationDeadline = longer.RevalidationInterval + TimeSpan.FromSeconds(1);

        var shorter = new EnvanexSessionOptions();
        shorter.ValidationDeadline = shorter.RevalidationInterval - TimeSpan.FromSeconds(1);

        Should.NotThrow(
            () => EnvanexSessionOptionsGuard.ThrowIfInvalid(shorter),
            "Control: a deadline one second shorter than the interval is valid, so the refusals below are about the boundary.");

        Should.Throw<InvalidOperationException>(() => EnvanexSessionOptionsGuard.ThrowIfInvalid(equal))
            .Message.ShouldContain("Auth:Session:ValidationDeadline");
        Should.Throw<InvalidOperationException>(() => EnvanexSessionOptionsGuard.ThrowIfInvalid(longer))
            .Message.ShouldContain("Auth:Session:ValidationDeadline");
    }

    [Fact]
    public void ThrowIfInvalid_WhenTheIntervalExceedsTheIdleTimeout_ShouldThrow()
    {
        var equal = new EnvanexSessionOptions();
        equal.RevalidationInterval = equal.IdleTimeout;

        var longer = new EnvanexSessionOptions();
        longer.RevalidationInterval = longer.IdleTimeout + TimeSpan.FromSeconds(1);

        Should.NotThrow(
            () => EnvanexSessionOptionsGuard.ThrowIfInvalid(equal),
            "Control: an interval equal to the idle timeout is valid, so the refusal below is about the excess.");

        Should.Throw<InvalidOperationException>(() => EnvanexSessionOptionsGuard.ThrowIfInvalid(longer))
            .Message.ShouldContain("Auth:Session:RevalidationInterval");
    }

    [Fact]
    public void ThrowIfInvalid_WhenTheIdleTimeoutExceedsTheAbsoluteLifetime_ShouldThrow()
    {
        var equal = new EnvanexSessionOptions();
        equal.IdleTimeout = equal.AbsoluteLifetime;

        var longer = new EnvanexSessionOptions();
        longer.IdleTimeout = longer.AbsoluteLifetime + TimeSpan.FromSeconds(1);

        Should.NotThrow(
            () => EnvanexSessionOptionsGuard.ThrowIfInvalid(equal),
            "Control: an idle timeout equal to the absolute lifetime is valid, so the refusal below is about the excess.");

        Should.Throw<InvalidOperationException>(() => EnvanexSessionOptionsGuard.ThrowIfInvalid(longer))
            .Message.ShouldContain("Auth:Session:IdleTimeout");
    }
}

using System.Globalization;
using System.Security.Claims;
using Envanex.Web.Authentication;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// No database. How a session's two instants travel in a principal, and the schedule derived from
/// them.
/// </summary>
public sealed class SessionTimesTests
{
    private const string AuthenticationType = "Envanex.Test";
    private const string NameClaimType = "test:name";
    private const string RoleClaimType = "test:role";

    private static readonly DateTimeOffset WholeSecond = new(2026, 11, 17, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void ApplyTo_ThenTryRead_ShouldRoundTripToTheSecond()
    {
        var startedAt = WholeSecond.AddMilliseconds(250);
        var validatedAt = WholeSecond.AddMinutes(20).AddMilliseconds(999);

        var principal = new SessionTimes(startedAt, validatedAt).ApplyTo(CreatePrincipal());

        SessionTimes.TryRead(principal, out var times).ShouldBeTrue();
        times.StartedAt.ShouldBe(WholeSecond);
        times.ValidatedAt.ShouldBe(WholeSecond.AddMinutes(20));
    }

    [Fact]
    public void ApplyTo_OnAPrincipalThatAlreadyCarriesSessionTimes_ShouldLeaveExactlyOneClaimOfEachType()
    {
        var first = new SessionTimes(WholeSecond, WholeSecond).ApplyTo(CreatePrincipal());

        var renewed = new SessionTimes(WholeSecond, WholeSecond.AddMinutes(15)).ApplyTo(first);

        renewed.FindAll(EnvanexSessionClaimTypes.StartedAt).Count().ShouldBe(1);
        renewed.FindAll(EnvanexSessionClaimTypes.ValidatedAt).Count().ShouldBe(1);

        SessionTimes.TryRead(renewed, out var times).ShouldBeTrue();
        times.ValidatedAt.ShouldBe(WholeSecond.AddMinutes(15));

        // A copy, not an edit: the principal it was applied to still carries its own times.
        SessionTimes.TryRead(first, out var original).ShouldBeTrue();
        original.ValidatedAt.ShouldBe(WholeSecond);
    }

    [Fact]
    public void ApplyTo_ShouldKeepTheIdentitysAuthenticationTypeAndClaimTypes()
    {
        var applied = new SessionTimes(WholeSecond, WholeSecond).ApplyTo(CreatePrincipal());

        var identity = applied.Identity.ShouldBeOfType<ClaimsIdentity>();
        identity.IsAuthenticated.ShouldBeTrue();
        identity.AuthenticationType.ShouldBe(AuthenticationType);
        identity.NameClaimType.ShouldBe(NameClaimType);
        identity.RoleClaimType.ShouldBe(RoleClaimType);
        identity.Name.ShouldBe("someone");
        applied.IsInRole("Viewer").ShouldBeTrue();
    }

    [Theory]
    [InlineData("StartedAtMissing")]
    [InlineData("ValidatedAtMissing")]
    [InlineData("StartedAtNotANumber")]
    [InlineData("ValidatedAtFractional")]
    [InlineData("StartedAtOutOfRange")]
    [InlineData("StartedAtDuplicated")]
    [InlineData("ValidatedAtDuplicated")]
    [InlineData("ValidatedAtStringValueType")]
    public void TryRead_WhenAClaimIsMissingMalformedOrDuplicated_ShouldReturnFalse(string defect)
    {
        var seconds = WholeSecond.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var startedAt = new List<string> { seconds };
        var validatedAt = new List<string> { seconds };
        var validatedAtValueType = ClaimValueTypes.Integer64;

        switch (defect)
        {
            case "StartedAtMissing":
                startedAt.Clear();
                break;
            case "ValidatedAtMissing":
                validatedAt.Clear();
                break;
            case "StartedAtNotANumber":
                startedAt[0] = "yesterday";
                break;
            case "ValidatedAtFractional":
                validatedAt[0] = seconds + ".5";
                break;
            case "StartedAtOutOfRange":
                startedAt[0] = long.MaxValue.ToString(CultureInfo.InvariantCulture);
                break;
            case "StartedAtDuplicated":
                startedAt.Add(seconds);
                break;
            case "ValidatedAtDuplicated":
                validatedAt.Add(seconds);
                break;
            case "ValidatedAtStringValueType":
                // Valid digits, but not written as an Integer64 claim.
                validatedAtValueType = ClaimValueTypes.String;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(defect), defect, "Not a defect this test knows.");
        }

        SessionTimes.TryRead(CreatePrincipalWithTimeClaims([seconds], [seconds]), out _)
            .ShouldBeTrue("Control: the same principal without the defect must read.");

        SessionTimes.TryRead(CreatePrincipalWithTimeClaims(startedAt, validatedAt, validatedAtValueType), out _)
            .ShouldBeFalse();
    }

    [Fact]
    public void TryRead_WhenValidatedAtPrecedesStartedAt_ShouldReturnFalse()
    {
        var principal = new SessionTimes(WholeSecond, WholeSecond.AddSeconds(-1)).ApplyTo(CreatePrincipal());

        SessionTimes.TryRead(principal, out _).ShouldBeFalse();
    }

    [Fact]
    public void FloorToSecond_ShouldDropTheSubSecondPart()
    {
        SessionTimes.FloorToSecond(WholeSecond.AddTicks(TimeSpan.TicksPerSecond - 1)).ShouldBe(WholeSecond);
        SessionTimes.FloorToSecond(WholeSecond.AddMilliseconds(1)).ShouldBe(WholeSecond);
        SessionTimes.FloorToSecond(WholeSecond).ShouldBe(WholeSecond);

        var offset = new DateTimeOffset(2026, 11, 17, 12, 30, 0, TimeSpan.FromHours(3)).AddMilliseconds(400);
        var floored = SessionTimes.FloorToSecond(offset);
        floored.Offset.ShouldBe(TimeSpan.FromHours(3));
        floored.ShouldBe(new DateTimeOffset(2026, 11, 17, 12, 30, 0, TimeSpan.FromHours(3)));
    }

    [Fact]
    public void Schedule_ShouldPlaceTheDueTimeTheLatestVerdictMomentAndTheCapFromTheirAnchors()
    {
        // Distinct spans, so that no sum can stand in for another.
        var options = new EnvanexSessionOptions
        {
            RevalidationInterval = TimeSpan.FromMinutes(7),
            ValidationDeadline = TimeSpan.FromSeconds(11),
            IdleTimeout = TimeSpan.FromHours(3),
            AbsoluteLifetime = TimeSpan.FromHours(5),
        };

        var anchor = WholeSecond.AddMinutes(42);
        var times = new SessionTimes(WholeSecond, anchor);

        SessionTimes.DueAt(anchor, options).ShouldBe(anchor + TimeSpan.FromMinutes(7));
        SessionTimes.LatestVerdictAt(anchor, options).ShouldBe(anchor + TimeSpan.FromMinutes(7) + TimeSpan.FromSeconds(11));

        // The cap rides on StartedAt, never on the last validation.
        times.EndsAt(options).ShouldBe(WholeSecond + TimeSpan.FromHours(5));
    }

    private static ClaimsPrincipal CreatePrincipal()
    {
        var identity = new ClaimsIdentity(
            [new Claim(NameClaimType, "someone"), new Claim(RoleClaimType, "Viewer")],
            AuthenticationType,
            NameClaimType,
            RoleClaimType);

        return new ClaimsPrincipal(identity);
    }

    private static ClaimsPrincipal CreatePrincipalWithTimeClaims(
        IEnumerable<string> startedAt,
        IEnumerable<string> validatedAt,
        string validatedAtValueType = ClaimValueTypes.Integer64)
    {
        var principal = CreatePrincipal();
        var identity = (ClaimsIdentity)principal.Identity!;

        foreach (var value in startedAt)
        {
            identity.AddClaim(new Claim(EnvanexSessionClaimTypes.StartedAt, value, ClaimValueTypes.Integer64));
        }

        foreach (var value in validatedAt)
        {
            identity.AddClaim(new Claim(EnvanexSessionClaimTypes.ValidatedAt, value, validatedAtValueType));
        }

        return principal;
    }
}

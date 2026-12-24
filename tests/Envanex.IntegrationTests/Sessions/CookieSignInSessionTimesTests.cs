using System.Net;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// A cookie sign-in starts a session: the cookie it issues carries the session times, both the
/// sign-in instant floored to the second.
/// </summary>
/// <remarks>
/// That the instant is captured before the credential check is a code property of
/// <see cref="CookieSignInService"/> (its first statement), checked at code review: no clock in the
/// credential path moves, so no test can tell the two orders apart.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class CookieSignInSessionTimesTests : IAsyncLifetime
{
    private const string Email = "cookie-sign-in-session-times@envanex.test";
    private const string Password = "Envanex-Session-Parola-1";

    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public CookieSignInSessionTimesTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SignIn_ShouldStampStartedAtAndValidatedAtWithTheSignInInstantFlooredToTheSecond()
    {
        await IdentitySeeder.EnsureUserAsync(_host.Factory.Services, Email, Password);

        try
        {
            _host.Clock.Advance(TimeSpan.FromMilliseconds(750));
            var signInInstant = _host.Clock.GetUtcNow();
            var floored = SessionTimes.FloorToSecond(signInInstant);

            signInInstant.ShouldNotBe(floored, "Control: the sign-in must happen at a fractional second.");

            using var client = CookieAuthHelper.CreateNonRedirectingClient(_host.Factory);
            var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(client, CookieAuthHelper.LoginPath);

            using var response = await CookieAuthHelper.PostLoginFormAsync(client, token, Email, Password);

            response.StatusCode.ShouldBe(HttpStatusCode.Found);

            var ticket = CookieAuthHelper.ReadAuthTicket(_host.Factory, response);

            SessionTimes.TryRead(ticket.Principal, out var times).ShouldBeTrue("The auth cookie carries no readable session times.");
            times.StartedAt.ShouldBe(floored);
            times.ValidatedAt.ShouldBe(floored);
        }
        finally
        {
            var remainder = _host.Clock.GetUtcNow().Ticks % TimeSpan.TicksPerSecond;

            if (remainder != 0)
            {
                _host.Clock.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerSecond - remainder));
            }
        }
    }
}

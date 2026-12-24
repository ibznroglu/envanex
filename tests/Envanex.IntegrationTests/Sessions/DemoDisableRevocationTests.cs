using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Envanex.Application.Authentication;
using Envanex.Application.Authentication.Commands;
using Envanex.Application.Authentication.DTOs;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Envanex.Web.Extensions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// What disabling the demo does to the demo account's sessions on the shared session host: its
/// cookie, its circuit, its refresh token, new sign-ins through both doors, and an access token it
/// already holds.
/// </summary>
/// <remarks>
/// The demo is enabled and disabled by calling <see cref="DemoAccountSeeder.SeedAsync"/> on a
/// <see cref="DemoSeederProvider"/>, which is what the next boot with those settings does. Every case
/// runs a positive control between the enable and the disable, so a refusal can come from nothing
/// but the case's own disable. Every boot with <c>Demo:Enabled=false</c> deletes every marked
/// account, so both shared hosts are booted before any case writes. On the session host, every request
/// accepted with a signed-in principal goes to <see cref="StaticAssetPath"/>, which renders no
/// component, and the one case that sets a state on a provider awaits the runs its set started after
/// disposing the scope.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed partial class DemoDisableRevocationTests : IAsyncLifetime
{
    private const string Password = "Envanex-Demo-Parola-1";
    private const string EmailPrefix = "demo-disable-";
    private const string EmailDomain = "@envanex.test";

    private const string StaticAssetPath = "/favicon.png";
    private const string LoginApiPath = "/api/auth/login";
    private const string RefreshApiPath = "/api/auth/refresh";
    private const string ReadPath = "/api/unit-of-measures";

    private const int RejectedEventId = 3101;
    private const int StateFailedEventId = 3201;
    private const int SignedOutEventId = 3202;

    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public DemoDisableRevocationTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private TimeSpan Interval => _host.Options.RevalidationInterval;

    private static string InvalidCredentialsMessage =>
        TurkishErrorMessages.GetMessage(AuthErrors.InvalidCredentials.Code, "untranslated");

    public async Task InitializeAsync()
    {
        // Both shared hosts boot before anything here writes: a boot with Demo:Enabled=false deletes
        // every marked account, so a host booting later would disable the demo under a case.
        _ = _fixture.WebApplicationFactory.Server;
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest()
    {
        var email = Email("cookie");
        var userId = await EnableTheDemoAsync(email);
        var validatedAt = SessionTimes.FloorToSecond(_host.Clock.GetUtcNow());
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);

        // Positive control: the demo cookie is accepted before the disable.
        using (var control = await client.GetAsync(StaticAssetPath))
        {
            control.StatusCode.ShouldBe(HttpStatusCode.OK);
            ClearsTheAuthCookie(control).ShouldBeFalse("Control: the demo cookie must be accepted before the disable.");
        }

        RejectionsFor(userId).ShouldBeEmpty("Control: the demo cookie must be accepted before the disable.");

        await DisableTheDemoAsync();
        (await UserExistsAsync(userId)).ShouldBeFalse("Control: the disable must delete the demo account.");

        // The documented window: until the cookie falls due, it is not read against the store.
        AdvanceTo(validatedAt + Interval - OneSecond);

        using (var inTheWindow = await client.GetAsync(StaticAssetPath))
        {
            inTheWindow.StatusCode.ShouldBe(HttpStatusCode.OK);
            ClearsTheAuthCookie(inTheWindow).ShouldBeFalse("The cookie was rejected before it fell due.");
        }

        RejectionsFor(userId).ShouldBeEmpty("The cookie was rejected before it fell due.");
        reads.CallCount.ShouldBe(0, "A request before the cookie fell due read the store.");

        AdvanceTo(validatedAt + Interval);

        using var due = await client.GetAsync(StaticAssetPath);

        due.StatusCode.ShouldBe(HttpStatusCode.OK);
        ClearsTheAuthCookie(due).ShouldBeTrue("The demo cookie outlived the disable past its due time.");
        reads.CallCount.ShouldBe(1);

        var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain(nameof(SessionVerdict.UserMissing));
    }

    [Fact]
    public async Task DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck()
    {
        var email = Email("circuit");
        var userId = await EnableTheDemoAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();

        // Built by the claims factory CookieSignInService uses, so it carries the stamp, the roles
        // and the marker a real cookie principal does.
        var principal = await SessionPrincipalFactory.CreateAsync(_host.Factory.Services, email, validatedAt, validatedAt);
        var reads = _host.Reader.For(userId);

        var scope = _host.Factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()
            .ShouldBeOfType<RevalidatingIdentityAuthenticationStateProvider>();
        var providerLock = ProviderLockProbe.FindLock(provider);
        var signedOut = new TaskCompletionSource<Task<AuthenticationState>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var runs = new List<Task>();

        provider.AuthenticationStateChanged += state =>
        {
            if (IsAnonymous(state))
            {
                signedOut.TrySetResult(state);
            }
        };

        try
        {
            var signedIn = Task.FromResult(new AuthenticationState(principal));

            // The run-await rule: the run this set starts is captured right after it, on this thread.
            provider.SetAuthenticationState(signedIn);
            runs.Add(provider.CurrentRun);

            provider.GetAuthenticationStateAsync().ShouldBeSameAs(signedIn, "Control: the circuit must be signed in.");

            // Positive control: the demo principal passes its first check before the disable.
            var firstVerdict = _host.TimeProvider.BlockNextReadUnder(providerLock);
            AdvanceTo(validatedAt + Interval);
            await reads.WaitForCallAsync(1);

            // The applied Valid's next wait is registered outside this case's calls (the
            // registration rule).
            var nextWait = _host.TimeProvider.ObserveTimerDueAt(validatedAt + Interval + Interval);
            await firstVerdict.Entered.WaitAsync(RealTimeBound);
            firstVerdict.Release();
            providerLock.TryEnter(RealTimeBound).ShouldBeTrue("The verdict did not leave the provider's lock within the bound.");
            providerLock.Exit();

            provider.GetAuthenticationStateAsync().ShouldBeSameAs(signedIn, "Control: the demo principal must pass its first check.");
            SignOutsFor(userId).ShouldBeEmpty("Control: the demo principal must pass its first check.");

            await DisableTheDemoAsync();
            (await UserExistsAsync(userId)).ShouldBeFalse("Control: the disable must delete the demo account.");

            await nextWait.WaitAsync(RealTimeBound);
            AdvanceTo(validatedAt + Interval + Interval);

            await signedOut.Task.WaitAsync(RealTimeBound);

            IsAnonymous(provider.GetAuthenticationStateAsync()).ShouldBeTrue("The demo circuit kept its principal after the disable.");
            reads.CallCount.ShouldBe(2);

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Level.ShouldBe(LogLevel.Information);
            record.Message.ShouldContain(nameof(SessionVerdict.UserMissing));
            _host.Logs.WithEventId(StateFailedEventId).ShouldBeEmpty("The provider logged an Error 3201 this case does not expect.");
        }
        finally
        {
            _host.TimeProvider.Disarm();
            scope.Dispose();
            await Task.WhenAll(runs).WaitAsync(RealTimeBound);
        }
    }

    [Fact]
    public async Task DemoDisable_ShouldRefuseTheDemoRefreshToken()
    {
        var email = Email("refresh");
        await EnableTheDemoAsync(email);
        using var client = _host.Factory.CreateClient();

        var login = await LogInAsync(client, email);

        // Positive control: the demo's refresh token rotates before the disable.
        string rotatedToken;

        using (var control = await client.PostAsJsonAsync(RefreshApiPath, new RefreshTokenCommand(login.RefreshToken)))
        {
            control.StatusCode.ShouldBe(HttpStatusCode.OK, "Control: the demo's refresh token must rotate before the disable.");
            rotatedToken = (await control.Content.ReadFromJsonAsync<AuthenticationResponse>()).ShouldNotBeNull().RefreshToken;
        }

        await DisableTheDemoAsync();

        using var refused = await client.PostAsJsonAsync(RefreshApiPath, new RefreshTokenCommand(rotatedToken));

        refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "The demo's refresh token outlived the disable.");
    }

    [Fact]
    public async Task DemoDisable_ShouldRefuseNewSignInsThroughBothDoors()
    {
        var email = Email("sign-in");
        await EnableTheDemoAsync(email);
        using var apiClient = _host.Factory.CreateClient();

        // Positive controls: both doors sign the demo in before the disable. The form's sign-in
        // throws unless it answers the redirect with the auth cookie.
        _ = await LogInAsync(apiClient, email);
        (await CookieAuthHelper.SignInAsync(_host.Factory, email, Password)).Dispose();

        await DisableTheDemoAsync();

        using (var api = await apiClient.PostAsJsonAsync(LoginApiPath, new LoginCommand(email, Password)))
        {
            api.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "The API signed the demo in after the disable.");
            (await ReadDetailAsync(api)).ShouldBe(InvalidCredentialsMessage);
        }

        using var formClient = CookieAuthHelper.CreateNonRedirectingClient(_host.Factory);
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(formClient, CookieAuthHelper.LoginPath);

        using var form = await CookieAuthHelper.PostLoginFormAsync(formClient, token, email, Password);

        form.StatusCode.ShouldBe(HttpStatusCode.OK, "The form did not answer the refused sign-in with its page.");
        CookieAuthHelper.GetAuthCookieHeaders(form).ShouldBeEmpty("The form signed the demo in after the disable.");
        ReadLoginError(await form.Content.ReadAsStringAsync()).ShouldBe(InvalidCredentialsMessage);
    }

    [Fact]
    public async Task DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime()
    {
        // On the shared, real-clock host: bearer lifetime validation may read the system clock, so no
        // case on the session host uses an access token.
        var factory = _fixture.WebApplicationFactory;
        var email = Email("access-token");
        await EnableTheDemoAsync(email);
        using var client = factory.CreateClient();

        var login = await LogInAsync(client, email);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        // Positive control: the demo's access token reads before the disable.
        using (var before = await client.GetAsync(ReadPath))
        {
            before.StatusCode.ShouldBe(HttpStatusCode.OK, "Control: the demo's access token must read before the disable.");
        }

        await DisableTheDemoAsync();

        // Not a revocation: the bearer path reads no user, so the token lives to its expiry.
        using (var after = await client.GetAsync(ReadPath))
        {
            after.StatusCode.ShouldBe(HttpStatusCode.OK, "The bearer path read the store, which the plan says it does not.");
        }

        var accessToken = new JsonWebToken(login.AccessToken);
        var lifetime = TimeSpan.FromSeconds(
            accessToken.GetPayloadValue<long>(JwtRegisteredClaimNames.Exp)
            - accessToken.GetPayloadValue<long>(JwtRegisteredClaimNames.Iat));
        var configured = factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value.AccessTokenMinutes;

        lifetime.ShouldBe(TimeSpan.FromMinutes(configured), "The access token's lifetime is not the host's Jwt:AccessTokenMinutes.");
    }

    [Fact]
    public async Task Deletion_ShouldRefuseTheUsersRefreshToken()
    {
        var email = Email("deletion");
        var userId = await RecreateUserAsync(email);
        using var client = _host.Factory.CreateClient();

        var login = await LogInAsync(client, email);

        // Positive control: the refresh token rotates before the deletion.
        string rotatedToken;

        using (var control = await client.PostAsJsonAsync(RefreshApiPath, new RefreshTokenCommand(login.RefreshToken)))
        {
            control.StatusCode.ShouldBe(HttpStatusCode.OK, "Control: the refresh token must rotate before the deletion.");
            rotatedToken = (await control.Content.ReadFromJsonAsync<AuthenticationResponse>()).ShouldNotBeNull().RefreshToken;
        }

        using (var scope = _host.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
            var user = (await userManager.FindByIdAsync(userId.ToString())).ShouldNotBeNull();

            (await userManager.DeleteAsync(user)).Succeeded.ShouldBeTrue("Control: the user must be deleted.");
        }

        using var refused = await client.PostAsJsonAsync(RefreshApiPath, new RefreshTokenCommand(rotatedToken));

        refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "A deleted user's refresh token still rotates.");
    }

    private static string Email(string name) => EmailPrefix + name + EmailDomain;

    private static bool Carries(CapturedLog record, Guid userId)
        => record.Message.Contains(userId.ToString(), StringComparison.OrdinalIgnoreCase);

    /// <summary>A completed state whose principal is not authenticated.</summary>
    private static bool IsAnonymous(Task<AuthenticationState> state)
        => state.IsCompletedSuccessfully && state.Result.User.Identity?.IsAuthenticated != true;

    /// <summary>An auth <c>Set-Cookie</c> with an empty value: the cookie's deletion.</summary>
    private static bool ClearsTheAuthCookie(HttpResponseMessage response)
        => CookieAuthHelper.GetAuthCookieHeaders(response).Any(header =>
        {
            var valueStart = CookieAuthHelper.AuthCookieName.Length + 1;
            var valueEnd = header.IndexOf(';', valueStart);

            return (valueEnd < 0 ? header.Length : valueEnd) == valueStart;
        });

    private static async Task<AuthenticationResponse> LogInAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(email, Password));

        response.StatusCode.ShouldBe(HttpStatusCode.OK, $"Control: '{email}' must sign in through the API.");

        return (await response.Content.ReadFromJsonAsync<AuthenticationResponse>()).ShouldNotBeNull();
    }

    private static async Task<string> ReadDetailAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return document.RootElement.GetProperty("detail").GetString().ShouldNotBeNull();
    }

    /// <summary>The decoded text of the login page's error element.</summary>
    private static string ReadLoginError(string body)
    {
        var match = LoginError().Match(body);

        match.Success.ShouldBeTrue("The page rendered no login error element.");

        return WebUtility.HtmlDecode(match.Groups["message"].Value);
    }

    [GeneratedRegex("<div id=\"login-error\"[^>]*>(?<message>[^<]*)</div>")]
    private static partial Regex LoginError();

    /// <summary>
    /// An enabled boot at <paramref name="email"/>: the demo account created, marked, lockout
    /// disabled and in <see cref="EnvanexRoles.Viewer"/>, and any earlier marked account deleted.
    /// </summary>
    private async Task<Guid> EnableTheDemoAsync(string email)
    {
        await using (var provider = DemoSeederProvider.Build(_fixture.ConnectionString, enabled: true, email, Password))
        {
            var result = await DemoAccountSeeder.SeedAsync(provider);

            result.IsSuccess.ShouldBeTrue($"Control: enabling the demo failed: {result.Error.Code}: {result.Error.Message}");
        }

        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Users
            .Where(user => user.Email == email)
            .Select(user => user.Id)
            .SingleAsync();
    }

    /// <summary>A disabled boot: every marked account deleted.</summary>
    private async Task DisableTheDemoAsync()
    {
        await using var provider = DemoSeederProvider.Build(_fixture.ConnectionString, enabled: false, Email("unused"), Password);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue($"Control: disabling the demo failed: {result.Error.Code}: {result.Error.Message}");
    }

    private async Task<bool> UserExistsAsync(Guid userId)
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Users.AnyAsync(user => user.Id == userId);
    }

    /// <summary>
    /// A fresh, unmarked user of this class in <see cref="EnvanexRoles.Viewer"/>: any user left at
    /// the email is deleted first.
    /// </summary>
    private async Task<Guid> RecreateUserAsync(string email)
    {
        var services = _host.Factory.Services;

        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);

        using (var scope = services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

            if (await userManager.FindByEmailAsync(email) is { } existing)
            {
                (await userManager.DeleteAsync(existing)).Succeeded.ShouldBeTrue();
            }
        }

        var userId = await IdentitySeeder.CreateUserAsync(services, email, Password);
        await IdentitySeeder.EnsureUserInRoleAsync(services, email, EnvanexRoles.Viewer);

        return userId;
    }

    private void AdvanceTo(DateTimeOffset instant)
    {
        var span = instant - _host.Clock.GetUtcNow();

        span.ShouldBeGreaterThanOrEqualTo(TimeSpan.Zero, "The clock only moves forward.");

        if (span > TimeSpan.Zero)
        {
            _host.Clock.Advance(span);
        }
    }

    private IReadOnlyList<CapturedLog> RejectionsFor(Guid userId)
        => [.. _host.Logs.WithEventId(RejectedEventId).Where(record => Carries(record, userId))];

    private IReadOnlyList<CapturedLog> SignOutsFor(Guid userId)
        => [.. _host.Logs.WithEventId(SignedOutEventId).Where(record => Carries(record, userId))];
}

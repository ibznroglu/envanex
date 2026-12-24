using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication;
using Envanex.Application.Authentication.Commands;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Envanex.Web.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit.Abstractions;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// A sign-in that meets a deletion or a concurrent change of its user while it is being served: what
/// each door answers, and that neither door issues a token or a cookie where the plan says none.
/// </summary>
/// <remarks>
/// Each case uses a user of its own and a host of its own: a host from the shared factory whose
/// <see cref="IIdentityService"/> is a <see cref="DeletingIdentityService"/> for the API deletion
/// case; one derived the same way from the session host's factory, sharing its clock, reader control
/// and logs, for the form deletion case; and one from the shared factory whose
/// <see cref="UserManager{TUser}"/> is an <see cref="InterferingUserManager"/> for the others. The
/// store's outcome under each interference is written to the test output.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed partial class DeletionWhileServingTests : IAsyncLifetime
{
    private const string Password = "Envanex-Silinen-Parola-1";
    private const string WrongPassword = "Envanex-Yanlis-Parola-9";
    private const string EmailPrefix = "deletion-serving-";
    private const string EmailDomain = "@envanex.test";

    private const string LoginApiPath = "/api/auth/login";
    private const string PagePath = "/";

    private const int IssueFoundNoUserEventId = 2004;
    private const int RejectedEventId = 3101;

    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly SqlServerFixture _fixture;
    private readonly ITestOutputHelper _output;
    private SessionTestHost _host = null!;

    public DeletionWhileServingTests(SqlServerFixture fixture, ITestOutputHelper output)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
        _output = output;
    }

    private static string InvalidCredentialsMessage =>
        TurkishErrorMessages.GetMessage(AuthErrors.InvalidCredentials.Code, "untranslated");

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail()
    {
        var email = Email("api-deleted");
        var userId = await RecreateUserAsync(_fixture.WebApplicationFactory.Services, email);
        using var logs = new CapturingLoggerProvider();

        await using var factory = _fixture.WebApplicationFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IdentityService>();
                services.AddScoped<IIdentityService, DeletingIdentityService>();
                services.AddSingleton<ILoggerProvider>(logs);
            }));

        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(email, Password));

        response.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError, await response.Content.ReadAsStringAsync());
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ReadDetailAsync(response)).ShouldBe(InvalidCredentialsMessage);

        (await UserExistsAsync(userId)).ShouldBeFalse("Control: the user must be deleted after the credential check.");
        (await CountRefreshTokensAsync(userId)).ShouldBe(0, "A refresh token was issued to a deleted user.");

        var record = await logs.WaitForAsync(IssueFoundNoUserEventId, userId);
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldNotContain(email, Case.Insensitive);
    }

    [Fact]
    public async Task LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldIssueACookieThatItsFirstDueRequestRejects()
    {
        var email = Email("form-deleted");
        var userId = await RecreateUserAsync(_host.Factory.Services, email);
        var reads = _host.Reader.For(userId);

        // Derived from the session host's factory, so it shares the session host's clock, reader
        // control and logs, and the test can make the cookie due.
        await using var factory = _host.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IdentityService>();
                services.AddScoped<IIdentityService, DeletingIdentityService>();
            }));

        using var client = CookieAuthHelper.CreateNonRedirectingClient(factory);
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(client, CookieAuthHelper.LoginPath);

        using (var signIn = await CookieAuthHelper.PostLoginFormAsync(client, token, email, Password))
        {
            // Accepted (H13): the credential check left the user tracked in the request's context,
            // so the form's own read finds it although it was deleted, and the form signs it in.
            signIn.StatusCode.ShouldBe(HttpStatusCode.Found, "The form did not answer the sign-in redirect.");
            CookieAuthHelper.GetAuthCookieHeaders(signIn).Count.ShouldBe(
                1, "The form issued no auth cookie for a user deleted after the credential check.");

            WriteClaims(factory, CookieAuthHelper.ReadAuthTicket(factory, signIn).Principal);
        }

        (await UserExistsAsync(userId)).ShouldBeFalse("Control: the user must be deleted after the credential check.");
        reads.CallCount.ShouldBe(0);

        AdvanceBy(_host.Options.RevalidationInterval + OneSecond);

        using var due = await client.GetAsync(PagePath);

        due.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetRedirectPath(due).ShouldBe(CookieAuthHelper.LoginPath);
        ClearsTheAuthCookie(due).ShouldBeTrue("The cookie issued to a deleted user was not cleared at its first due request.");
        reads.CallCount.ShouldBe(1);

        var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
        record.Message.ShouldContain(nameof(SessionVerdict.UserMissing));
    }

    [Theory]
    [InlineData(nameof(InterferencePoint.BeforeAccessFailed), nameof(Interference.DeleteUser))]
    [InlineData(nameof(InterferencePoint.BeforeResetAccessFailedCount), nameof(Interference.DeleteUser))]
    [InlineData(nameof(InterferencePoint.BeforeResetAccessFailedCount), nameof(Interference.CommitAccessFailedFromAnotherScope))]
    public async Task LoginApi_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldAnswer401WithTheInvalidCredentialsDetail(
        string point, string interference)
    {
        var (plan, userId) = await ArrangeInterferenceAsync("api", point, interference);

        await using var factory = CreateInterferingHost(plan);
        using var client = factory.CreateClient();

        if (plan.Point == InterferencePoint.BeforeResetAccessFailedCount)
        {
            // One wrong password first, so that the right one's reset has a count to write.
            using var wrong = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(plan.Email, WrongPassword));

            wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            plan.StoreOutcome.ShouldBeNull("Control: the wrong password must not reach the reset.");
        }

        using var response = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(plan.Email, PasswordFor(plan)));

        WriteStoreOutcome(plan);
        plan.StoreOutcome.ShouldNotBeNull("Control: the interference did not happen, so this case proves nothing.");

        response.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError, await response.Content.ReadAsStringAsync());
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ReadDetailAsync(response)).ShouldBe(InvalidCredentialsMessage);
        (await CountRefreshTokensAsync(userId)).ShouldBe(0, "A refresh token was issued after the credential check lost its write.");
    }

    [Theory]
    [InlineData(nameof(InterferencePoint.BeforeAccessFailed), nameof(Interference.DeleteUser))]
    [InlineData(nameof(InterferencePoint.BeforeResetAccessFailedCount), nameof(Interference.DeleteUser))]
    [InlineData(nameof(InterferencePoint.BeforeResetAccessFailedCount), nameof(Interference.CommitAccessFailedFromAnotherScope))]
    public async Task LoginForm_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldShowTheLoginErrorAndSetNoCookie(
        string point, string interference)
    {
        var (plan, _) = await ArrangeInterferenceAsync("form", point, interference);

        await using var factory = CreateInterferingHost(plan);
        using var client = CookieAuthHelper.CreateNonRedirectingClient(factory);
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(client, CookieAuthHelper.LoginPath);

        if (plan.Point == InterferencePoint.BeforeResetAccessFailedCount)
        {
            // One wrong password first, so that the right one's reset has a count to write.
            using var wrong = await CookieAuthHelper.PostLoginFormAsync(client, token, plan.Email, WrongPassword);

            wrong.StatusCode.ShouldBe(HttpStatusCode.OK);
            CookieAuthHelper.GetAuthCookieHeaders(wrong).ShouldBeEmpty();
            plan.StoreOutcome.ShouldBeNull("Control: the wrong password must not reach the reset.");
        }

        using var response = await CookieAuthHelper.PostLoginFormAsync(client, token, plan.Email, PasswordFor(plan));

        WriteStoreOutcome(plan);
        plan.StoreOutcome.ShouldNotBeNull("Control: the interference did not happen, so this case proves nothing.");

        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldNotBe(HttpStatusCode.InternalServerError);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, "The form did not answer the refused sign-in with its page.");
        CookieAuthHelper.GetAuthCookieHeaders(response).ShouldBeEmpty("The form set an auth cookie after the credential check lost its write.");
        ReadLoginError(body).ShouldBe(InvalidCredentialsMessage);
    }

    [Fact]
    public async Task Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs()
    {
        var (plan, _) = await ArrangeInterferenceAsync(
            "after",
            nameof(InterferencePoint.BeforeResetAccessFailedCount),
            nameof(Interference.CommitAccessFailedFromAnotherScope));

        await using var factory = CreateInterferingHost(plan);
        using var client = factory.CreateClient();

        // The refusal first, reproduced on this user and this host.
        using (var wrong = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(plan.Email, WrongPassword)))
        {
            wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using (var refused = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(plan.Email, Password)))
        {
            WriteStoreOutcome(plan);
            plan.StoreOutcome.ShouldNotBeNull("Control: the interference did not happen, so this case proves nothing.");
            refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "Control: the reset that lost its write must refuse the sign-in.");
        }

        // No new conflict: only that sign-in works again, not that the failure happens only once.
        plan.Armed = false;

        using var signedIn = await client.PostAsJsonAsync(LoginApiPath, new LoginCommand(plan.Email, Password));

        signedIn.StatusCode.ShouldBe(HttpStatusCode.OK, await signedIn.Content.ReadAsStringAsync());
    }

    private static string Email(string name) => EmailPrefix + name + EmailDomain;

    /// <summary>The password the request under test sends: wrong to reach AccessFailedAsync, right to reach the reset.</summary>
    private static string PasswordFor(InterferencePlan plan)
        => plan.Point == InterferencePoint.BeforeAccessFailed ? WrongPassword : Password;

    /// <summary>An auth <c>Set-Cookie</c> with an empty value: the cookie's deletion.</summary>
    private static bool ClearsTheAuthCookie(HttpResponseMessage response)
        => CookieAuthHelper.GetAuthCookieHeaders(response).Any(header =>
        {
            var valueStart = CookieAuthHelper.AuthCookieName.Length + 1;
            var valueEnd = header.IndexOf(';', valueStart);

            return (valueEnd < 0 ? header.Length : valueEnd) == valueStart;
        });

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
    /// The case's own user and plan. The point and the interference arrive as names, because the
    /// test method is public and the enums are internal.
    /// </summary>
    private async Task<(InterferencePlan Plan, Guid UserId)> ArrangeInterferenceAsync(string door, string point, string interference)
    {
        var parsedPoint = Enum.Parse<InterferencePoint>(point);
        var parsedInterference = Enum.Parse<Interference>(interference);

        var row = (parsedPoint, parsedInterference) switch
        {
            (InterferencePoint.BeforeAccessFailed, Interference.DeleteUser) => "failed-deleted",
            (InterferencePoint.BeforeResetAccessFailedCount, Interference.DeleteUser) => "reset-deleted",
            (InterferencePoint.BeforeResetAccessFailedCount, Interference.CommitAccessFailedFromAnotherScope) => "reset-committed",
            _ => throw new ArgumentOutOfRangeException(nameof(point), point, "Not a row this class sets up."),
        };

        var email = Email($"{door}-{row}");
        var userId = await RecreateUserAsync(_fixture.WebApplicationFactory.Services, email);

        return (new InterferencePlan(email, parsedPoint, parsedInterference), userId);
    }

    private WebApplicationFactory<Program> CreateInterferingHost(InterferencePlan plan)
        => _fixture.WebApplicationFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                // After the host's own registration, so this is the one the container resolves.
                services.AddScoped<UserManager<EnvanexUser>, InterferingUserManager>();
                services.AddSingleton(plan);
            }));

    private void WriteStoreOutcome(InterferencePlan plan)
        => _output.WriteLine($"StoreOutcome ({plan.Point}, {plan.Interference}): {plan.StoreOutcome ?? "(no interference)"}");

    /// <summary>
    /// This interleaving's cookie claims, an observation only. The security stamp's value is
    /// redacted.
    /// </summary>
    private void WriteClaims(WebApplicationFactory<Program> factory, ClaimsPrincipal principal)
    {
        var stampType = factory.Services
            .GetRequiredService<IOptions<IdentityOptions>>().Value.ClaimsIdentity.SecurityStampClaimType;

        _output.WriteLine("The cookie's claims in this interleaving:");

        foreach (var claim in principal.Claims)
        {
            var value = string.Equals(claim.Type, stampType, StringComparison.Ordinal) ? "[redacted]" : claim.Value;

            _output.WriteLine($"  {claim.Type} = {value}");
        }
    }

    private void AdvanceBy(TimeSpan span)
    {
        span.ShouldBeGreaterThan(TimeSpan.Zero, "The clock only moves forward.");

        _host.Clock.Advance(span);
    }

    private async Task<bool> UserExistsAsync(Guid userId)
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Users.AnyAsync(user => user.Id == userId);
    }

    private async Task<int> CountRefreshTokensAsync(Guid userId)
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.RefreshTokens.CountAsync(token => token.UserId == userId);
    }

    /// <summary>
    /// A fresh user of this class in <see cref="EnvanexRoles.Viewer"/>: any user left at the email is
    /// deleted first, so no state from an earlier run of the case survives.
    /// </summary>
    private static async Task<Guid> RecreateUserAsync(IServiceProvider services, string email)
    {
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
}

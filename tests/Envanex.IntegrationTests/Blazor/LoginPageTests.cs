using System.Net;
using System.Text.RegularExpressions;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Extensions;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The statically rendered <c>/login</c> page, driven the way a browser drives it: GET the form,
/// POST it back with the antiforgery token it carried.
/// </summary>
/// <remarks>
/// The identity tables are not reset here. Every user this class touches is its own, created
/// idempotently, so leaving the collection's other users and their cached tokens alone costs
/// nothing and saves a re-mint in every class that runs after this one.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed partial class LoginPageTests : IAsyncLifetime
{
    private const string TestEmail = "login-page@envanex.test";
    private const string LockedOutEmail = "login-page-locked-out@envanex.test";
    private const string TestPassword = "Envanex-Test-Parola-1";
    private const string WrongPassword = "Yanlis-Test-Parola-9";

    private readonly SqlServerFixture _fixture;
    private HttpClient _client = null!;

    public LoginPageTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private static string InvalidCredentialsMessage =>
        TurkishErrorMessages.GetMessage("Auth.InvalidCredentials", "untranslated");

    public async Task InitializeAsync()
    {
        await IdentitySeeder.EnsureUserAsync(_fixture.WebApplicationFactory.Services, TestEmail, TestPassword);

        _client = CookieAuthHelper.CreateNonRedirectingClient(_fixture.WebApplicationFactory);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetLoginPage_ShouldReturn200CarryingAnAntiforgeryTokenField()
    {
        using var response = await _client.GetAsync(CookieAuthHelper.LoginPath);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadAsStringAsync();

        body.ShouldContain(
            $"name=\"{CookieAuthHelper.AntiforgeryFieldName}\"",
            Case.Sensitive,
            "The login form rendered no antiforgery field, so no POST of it could ever pass UseAntiforgery.");

        (await CookieAuthHelper.ReadAntiforgeryTokenAsync(_client, CookieAuthHelper.LoginPath))
            .ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task PostLoginForm_WithValidCredentials_ShouldSetTheAuthCookieAndRedirectToHome()
    {
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(_client, CookieAuthHelper.LoginPath);

        using var response = await CookieAuthHelper.PostLoginFormAsync(_client, token, TestEmail, TestPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetRedirectPath(response).ShouldBe("/");

        var authCookie = CookieAuthHelper.GetAuthCookieHeaders(response).ShouldHaveSingleItem();

        authCookie.ShouldContain("httponly", Case.Insensitive);
        authCookie.ShouldContain("samesite=lax", Case.Insensitive);
    }

    [Fact]
    public async Task PostLoginForm_WithAnInvalidPassword_ShouldNotSetACookieAndShouldRenderTheTurkishCredentialMessage()
    {
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(_client, CookieAuthHelper.LoginPath);

        using var response = await CookieAuthHelper.PostLoginFormAsync(_client, token, TestEmail, WrongPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        CookieAuthHelper.GetAuthCookieHeaders(response).ShouldBeEmpty();

        var body = await response.Content.ReadAsStringAsync();

        ReadErrorMessage(body).ShouldBe(InvalidCredentialsMessage);
        body.ShouldNotContain(
            WrongPassword,
            Case.Sensitive,
            "The re-rendered form echoed the submitted password back into the page.");
    }

    [Fact]
    public async Task PostLoginForm_WithAnInvalidPassword_ShouldTieTheMessageToBothFieldsAndToTheTab()
    {
        // From the address that a sign-out leaves behind, so the message also has to replace the notice.
        const string afterSignOut = CookieAuthHelper.LoginPath + "?notice=signed-out";
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(_client, afterSignOut);

        using var response = await CookieAuthHelper.PostFormAsync(
            _client,
            afterSignOut,
            CookieAuthHelper.LoginFormName,
            token,
            [new("Input.Email", TestEmail), new("Input.Password", WrongPassword)]);

        var body = await response.Content.ReadAsStringAsync();

        // A screen reader reads the tab's title when the page comes back, and the description when a
        // field takes the focus. Without these the message is only there for whoever sees it.
        DescribedByTheError().Count(body).ShouldBe(2);
        body.ShouldContain("<title>Hata: ");
        body.ShouldNotContain("id=\"login-notice\"");
    }

    [Fact]
    public async Task GetLoginPage_WhileSignedIn_ShouldRedirectToHome()
    {
        using var client = await CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, TestEmail, TestPassword);

        using var response = await client.GetAsync(CookieAuthHelper.LoginPath);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetRedirectPath(response).ShouldBe("/");
    }

    // Only the page is closed to someone who is signed in. A post is a sign-in attempt, whoever sends
    // it. The token comes from the sign-out page, because the login page no longer hands one out here.
    [Fact]
    public async Task PostLoginForm_WhileSignedIn_ShouldSignInAgain()
    {
        using var client = await CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, TestEmail, TestPassword);
        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(client, CookieAuthHelper.SignOutPath);

        using var response = await CookieAuthHelper.PostLoginFormAsync(client, token, TestEmail, TestPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetAuthCookieHeaders(response).ShouldHaveSingleItem();
    }

    // The notice comes from the address, so anyone can write one: the page knows its own notices and
    // shows nothing for any other value.
    [Theory]
    [InlineData("?notice=signed-out", true)]
    [InlineData("?notice=session-ended", true)]
    [InlineData("", false)]
    [InlineData("?notice=your-account-was-closed", false)]
    public async Task GetLoginPage_ShouldShowANoticeOnlyWhenItKnowsIt(string query, bool shown)
    {
        var body = await _client.GetStringAsync(CookieAuthHelper.LoginPath + query);

        body.Contains("id=\"login-notice\"", StringComparison.Ordinal).ShouldBe(shown);
        body.ShouldNotContain("aria-describedby");
    }

    // The shelves are a picture made of text. Without the attribute a screen reader reads ten products,
    // codes and prices included, before it reaches the form.
    [Fact]
    public async Task GetLoginPage_ShouldHideTheShelvesFromAScreenReader()
    {
        var body = await _client.GetStringAsync(CookieAuthHelper.LoginPath);

        var shelves = Shelves().Match(body);
        shelves.Success.ShouldBeTrue("The login page renders no shelves.");
        shelves.Value.ShouldContain("aria-hidden=\"true\"");

        // Every label of the page is in there, and nothing in there can take the focus.
        var hidden = DivFrom(body, shelves.Index);
        LabelCode().Count(hidden).ShouldBeGreaterThan(0, "Control: the shelves hold labels.");
        LabelCode().Count(hidden).ShouldBe(LabelCode().Count(body), "A label stands outside the hidden shelves.");
        hidden.ShouldNotContain("<a ");
        hidden.ShouldNotContain("<button");
        hidden.ShouldNotContain("<input");
    }

    [Fact]
    public async Task PostLoginForm_WithNoAntiforgeryToken_ShouldReturn400()
    {
        // The GET is still made, so the antiforgery cookie is present: only the form field is
        // missing, which is what isolates the token as the cause of the 400.
        await CookieAuthHelper.ReadAntiforgeryTokenAsync(_client, CookieAuthHelper.LoginPath);

        using var response = await CookieAuthHelper.PostLoginFormAsync(_client, null, TestEmail, TestPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        CookieAuthHelper.GetAuthCookieHeaders(response).ShouldBeEmpty();
    }

    [Fact]
    public async Task PostLoginForm_ForALockedOutAccount_ShouldRenderTheSameTurkishMessageAsAWrongPassword()
    {
        var services = _fixture.WebApplicationFactory.Services;
        await IdentitySeeder.EnsureUserAsync(services, LockedOutEmail, TestPassword);
        await IdentitySeeder.LockOutAsync(services, LockedOutEmail);

        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(_client, CookieAuthHelper.LoginPath);

        using var wrongPassword = await CookieAuthHelper.PostLoginFormAsync(_client, token, TestEmail, WrongPassword);

        // The correct password, on purpose: the only thing standing between this attempt and a
        // cookie is the lockout, and the page must not say so.
        using var lockedOut = await CookieAuthHelper.PostLoginFormAsync(_client, token, LockedOutEmail, TestPassword);

        lockedOut.StatusCode.ShouldBe(HttpStatusCode.OK);
        CookieAuthHelper.GetAuthCookieHeaders(lockedOut).ShouldBeEmpty();

        var lockedOutMessage = ReadErrorMessage(await lockedOut.Content.ReadAsStringAsync());
        var wrongPasswordMessage = ReadErrorMessage(await wrongPassword.Content.ReadAsStringAsync());

        lockedOutMessage.ShouldBe(
            wrongPasswordMessage,
            "A locked-out account must be indistinguishable from a wrong password (ADR 0007).");
        lockedOutMessage.ShouldBe(InvalidCredentialsMessage);
    }

    /// <summary>
    /// The decoded text of the page's error element. Decoded because the renderer writes the Turkish
    /// letters as character references.
    /// </summary>
    private static string ReadErrorMessage(string body)
    {
        var match = LoginError().Match(body);

        match.Success.ShouldBeTrue("The page rendered no login error element.");

        return WebUtility.HtmlDecode(match.Groups["message"].Value);
    }

    /// <summary>The div that starts at <paramref name="start"/>, up to its own closing tag.</summary>
    private static string DivFrom(string body, int start)
    {
        var depth = 0;

        foreach (Match tag in DivTag().Matches(body, start))
        {
            depth += tag.Value == "</div>" ? -1 : 1;

            if (depth == 0)
            {
                return body[start..(tag.Index + tag.Length)];
            }
        }

        throw new InvalidOperationException("The div is never closed.");
    }

    [GeneratedRegex("<div id=\"login-error\"[^>]*>(?<message>[^<]*)</div>")]
    private static partial Regex LoginError();

    [GeneratedRegex("<div class=\"rails\"[^>]*>")]
    private static partial Regex Shelves();

    [GeneratedRegex("<div[ >]|</div>")]
    private static partial Regex DivTag();

    [GeneratedRegex("<p class=\"label-code ")]
    private static partial Regex LabelCode();

    [GeneratedRegex("<input[^>]*aria-describedby=\"login-error\"")]
    private static partial Regex DescribedByTheError();
}

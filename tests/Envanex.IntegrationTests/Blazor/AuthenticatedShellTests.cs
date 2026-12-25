using System.Net;
using System.Text.RegularExpressions;
using Envanex.Application.Authentication;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The shell around the signed-in pages: who is signed in, the way out and the way past the menu, and
/// what an anonymous visitor gets instead.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class AuthenticatedShellTests
{
    private const string TestPassword = "Envanex-Test-Parola-1";

    private readonly SqlServerFixture _fixture;

    public AuthenticatedShellTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Fact]
    public async Task GetHome_WhileSignedInAsAnAdministrator_ShouldRenderTheSignedInUsersEmailInTheHeader()
    {
        var services = _fixture.WebApplicationFactory.Services;
        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Administrator);
        await IdentitySeeder.EnsureUserAsync(services, SqlServerFixture.AdministratorEmail, SqlServerFixture.SeededPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(services, SqlServerFixture.AdministratorEmail, EnvanexRoles.Administrator);

        using var client = await CookieAuthHelper.SignInAsync(
            _fixture.WebApplicationFactory, SqlServerFixture.AdministratorEmail, SqlServerFixture.SeededPassword);

        using var response = await client.GetAsync("/");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var match = NavUserEmail().Match(await response.Content.ReadAsStringAsync());

        match.Success.ShouldBeTrue("The header rendered no signed-in user element.");
        WebUtility.HtmlDecode(match.Groups["email"].Value).ShouldBe(SqlServerFixture.AdministratorEmail);
    }

    [Fact]
    public async Task GetHome_WhileSignedOut_ShouldRedirectToTheLoginPage()
    {
        // Denied at the endpoint layer, and answered by the cookie scheme's LoginPath: under static
        // server rendering AuthorizeRouteView never gets as far as rendering (PR 6b Spike D).
        using var client = CookieAuthHelper.CreateNonRedirectingClient(_fixture.WebApplicationFactory);

        using var response = await client.GetAsync("/");

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
    }

    // The shell renders the button twice, for a wide and for a narrow screen, and CSS shows one. This
    // posts what each form really holds, so a form that lost its token or its handler name fails here.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task ShellSignOutButton_ShouldSignOutInOnePostAndLandOnALoginPageThatSaysSo(int which)
    {
        const string email = "shell-sign-out@envanex.test";
        await EnsureViewerAsync(email);

        using var client = await CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, email, TestPassword);

        var forms = SignOutForm().Matches(await client.GetStringAsync("/"));
        forms.Count.ShouldBe(2, "The shell must render one sign-out form for each of its two widths.");

        var fields = HiddenField().Matches(forms[which].Value)
            .Select(field => KeyValuePair.Create(field.Groups["name"].Value, WebUtility.HtmlDecode(field.Groups["value"].Value)));

        using var content = new FormUrlEncodedContent(fields);
        using var response = await client.PostAsync(CookieAuthHelper.SignOutPath, content);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetAuthCookieHeaders(response)
            .ShouldHaveSingleItem()
            .ShouldContain("expires=Thu, 01 Jan 1970", Case.Insensitive);

        (await client.GetStringAsync(response.Headers.Location)).ShouldContain("id=\"login-notice\"");
    }

    // By the marker claim, not by the address: Demo:Email can change, and an account that only shares
    // the address is not the demo.
    [Fact]
    public async Task GetHome_ShouldShowTheDemoBadgeOnlyToTheAccountThatCarriesTheMarker()
    {
        const string plainEmail = "shell-plain@envanex.test";
        const string demoEmail = "shell-demo@envanex.test";
        await EnsureViewerAsync(plainEmail);
        await EnsureViewerAsync(demoEmail);

        using var scope = _fixture.WebApplicationFactory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var demo = (await userManager.FindByEmailAsync(demoEmail)).ShouldNotBeNull();

        try
        {
            (await userManager.AddClaimAsync(demo, DemoAccountMarker.CreateClaim())).Succeeded.ShouldBeTrue();

            (await ReadHomeAsync(demoEmail)).ShouldContain("badge-demo");
            (await ReadHomeAsync(plainEmail)).ShouldNotContain("badge-demo");
        }
        finally
        {
            // Every host that boots with the demo off deletes marked accounts, so none is left behind
            // for another class to trip over.
            (await userManager.DeleteAsync(demo)).Succeeded.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task GetHome_ShouldOfferALinkThatSkipsTheMenu()
    {
        const string email = "shell-skip-link@envanex.test";
        await EnsureViewerAsync(email);

        var body = await ReadHomeAsync(email);

        // Left to the browser: enhanced navigation would scroll to the target without moving the focus
        // there, and the focus is the point of the link.
        var link = SkipLink().Match(body);
        link.Success.ShouldBeTrue("The shell renders no skip link.");
        link.Value.ShouldContain("data-enhance-nav=\"false\"");
        link.Index.ShouldBeLessThan(body.IndexOf("<nav", StringComparison.Ordinal), "The link has to come before what it skips.");

        // Its target exists, and can take the focus.
        var main = MainElement().Match(body);
        main.Groups["id"].Value.ShouldBe(link.Groups["target"].Value);
        main.Value.ShouldContain("tabindex=\"-1\"");
    }

    // A navigation ends with the focus on the h1, so the next Tab goes to whatever follows it in the
    // markup. That must be the page, never the button that signs out.
    [Fact]
    public async Task GetHome_ShouldPutTheHeadingAfterTheSignOutButtons()
    {
        const string email = "shell-heading@envanex.test";
        await EnsureViewerAsync(email);

        var body = await ReadHomeAsync(email);

        var lastForm = SignOutForm().Matches(body).Last();
        body.IndexOf("<h1", StringComparison.Ordinal).ShouldBeGreaterThan(lastForm.Index + lastForm.Length);
    }

    private async Task EnsureViewerAsync(string email)
    {
        var services = _fixture.WebApplicationFactory.Services;
        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);
        await IdentitySeeder.EnsureUserAsync(services, email, TestPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(services, email, EnvanexRoles.Viewer);
    }

    private async Task<string> ReadHomeAsync(string email)
    {
        using var client = await CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, email, TestPassword);

        return await client.GetStringAsync("/");
    }

    [GeneratedRegex("<span id=\"nav-user-email\"[^>]*>(?<email>[^<]*)</span>")]
    private static partial Regex NavUserEmail();

    [GeneratedRegex("<form method=\"post\" action=\"sign-out\".*?</form>", RegexOptions.Singleline)]
    private static partial Regex SignOutForm();

    [GeneratedRegex("<input type=\"hidden\" name=\"(?<name>[^\"]*)\" value=\"(?<value>[^\"]*)\"")]
    private static partial Regex HiddenField();

    [GeneratedRegex("<a class=\"skip-link\" href=\"\\./#(?<target>[^\"]*)\"[^>]*>")]
    private static partial Regex SkipLink();

    [GeneratedRegex("<main id=\"(?<id>[^\"]*)\"[^>]*>")]
    private static partial Regex MainElement();
}

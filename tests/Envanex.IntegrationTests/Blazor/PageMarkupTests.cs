using System.Net;
using System.Text.RegularExpressions;
using Envanex.Application.Authentication;
using Envanex.IntegrationTests.Fixtures;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// What every page owes its reader, whatever it shows: a document marked as Turkish, one main
/// landmark, and one h1 that the browser tab repeats.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class PageMarkupTests : IAsyncLifetime
{
    private const string TestEmail = "page-markup@envanex.test";
    private const string TestPassword = "Envanex-Test-Parola-1";

    private readonly SqlServerFixture _fixture;

    public PageMarkupTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        var services = _fixture.WebApplicationFactory.Services;
        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);
        await IdentitySeeder.EnsureUserAsync(services, TestEmail, TestPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(services, TestEmail, EnvanexRoles.Viewer);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("/login", false, "Giriş yap")]
    [InlineData("/not-found", false, "Sayfa bulunamadı")]
    [InlineData("/Error", false, "Bir hata oluştu")]
    [InlineData("/", true, "Ürünler")]
    [InlineData("/sign-out", true, "Oturumu kapat")]
    public async Task Page_ShouldBeTurkishWithOneMainAndOneHeadingThatTheTabRepeats(string path, bool signedIn, string heading)
    {
        var body = await ReadPageAsync(path, signedIn);

        body.ShouldContain("<html lang=\"tr\">");
        MainElement().Count(body).ShouldBe(1, $"{path} must have exactly one main landmark.");
        HeadingStart().Count(body).ShouldBe(1, $"{path} must have exactly one h1.");
        Text(HeadingElement().Matches(body).ShouldHaveSingleItem()).ShouldBe(heading);
        Text(TitleElement().Matches(body).ShouldHaveSingleItem()).ShouldBe($"{heading} · Envanex");
    }

    // The faces beside the text face reach the head through HeadContent, and a page that adds a second
    // HeadContent would replace the first without a word.
    [Theory]
    [InlineData("/login", false, "sofia-sans-extra-condensed-latin")]
    [InlineData("/not-found", false, "sofia-sans-extra-condensed-latin")]
    [InlineData("/Error", false, "sofia-sans-extra-condensed-latin")]
    [InlineData("/", true, "sofia-sans-condensed-latin sofia-sans-extra-condensed-latin")]
    [InlineData("/sign-out", true, "sofia-sans-extra-condensed-latin")]
    public async Task Page_ShouldPreloadTheFacesThatItsTextIsSetIn(string path, bool signedIn, string faces)
    {
        ArgumentNullException.ThrowIfNull(faces);

        FontPreload().Matches(await ReadPageAsync(path, signedIn))
            .Select(match => match.Groups["face"].Value)
            .ShouldBe(["sofia-sans-latin", "sofia-sans-latin-ext", .. faces.Split(' ')], ignoreOrder: true);
    }

    private async Task<string> ReadPageAsync(string path, bool signedIn)
    {
        using var client = signedIn
            ? await CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, TestEmail, TestPassword)
            : CookieAuthHelper.CreateNonRedirectingClient(_fixture.WebApplicationFactory);

        using var response = await client.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, $"Control: {path} must render.");

        return await response.Content.ReadAsStringAsync();
    }

    // Decoded because the renderer writes the Turkish letters as character references.
    private static string Text(Match match) => WebUtility.HtmlDecode(match.Groups["text"].Value).Trim();

    [GeneratedRegex("<main[ >]")]
    private static partial Regex MainElement();

    [GeneratedRegex("<h1[ >]")]
    private static partial Regex HeadingStart();

    [GeneratedRegex("<h1[^>]*>(?<text>[^<]*)</h1>")]
    private static partial Regex HeadingElement();

    [GeneratedRegex("<title>(?<text>[^<]*)</title>")]
    private static partial Regex TitleElement();

    [GeneratedRegex("<link rel=\"preload\" href=\"fonts/(?<face>[^\"]+)[.]woff2\"")]
    private static partial Regex FontPreload();
}

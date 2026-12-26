using Envanex.IntegrationTests.Fixtures;
using Microsoft.Playwright;
using Shouldly;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// The ways into the circuit and out of it: signing in, signing out, and the pages outside the circuit that lead
/// back to one inside.
/// </summary>
[Collection(BrowserCollection.Name)]
public sealed class SignInTests
{
    private readonly BrowserFixture _fixture;

    public SignInTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Fact]
    public async Task SignIn_ShouldLeadToAListThatAnswers_AndSignOutShouldEndIt()
    {
        await using var visit = await _fixture.OpenAsync(_fixture.Site.Address);
        var page = visit.Page;

        await page.GotoAsync("/");
        await Expect(page).ToHaveURLAsync("/login?ReturnUrl=%2F");

        await page.Locator("#login-email").FillAsync(BrowserFixture.ReaderEmail);
        await page.Locator("#login-password").FillAsync("a-wrong-password");
        await page.GetByRole(AriaRole.Button, new() { Name = "Giriş yap" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Alert)).ToContainTextAsync("E-posta veya parola hatalı.");
        await Axe.ShouldFindNothingAsync(page);

        await page.Locator("#login-password").FillAsync(BrowserFixture.Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Giriş yap" }).ClickAsync();
        await Expect(page).ToHaveURLAsync("/");
        await visit.WaitForTheCircuitAsync();
        await ShouldAnswerAsync(page);

        await page.GetByRole(AriaRole.Button, new() { Name = "Çıkış yap" }).ClickAsync();
        await Expect(page).ToHaveURLAsync("/login?notice=signed-out");
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Oturumunuz kapatıldı.");

        // Whoever uses the computer next goes back, and finds no products.
        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync("/login?ReturnUrl=%2F%3Fpage%3D2");
        await page.GotoAsync("/");
        await Expect(page).ToHaveURLAsync("/login?ReturnUrl=%2F");
        visit.ShouldHaveNoComplaints();
    }

    // The first HTML is the page: its links and forms work before any script has run, and without one.
    [Fact]
    public async Task Reader_WithoutScripts_ShouldGetInAndToAProductAndOut()
    {
        await using var visit = await _fixture.OpenAsync(_fixture.Site.Address, width: 390, height: 844, runsScripts: false);
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        await page.GotoAsync("/");
        await page.Locator("#login-email").FillAsync(BrowserFixture.ReaderEmail);
        await page.Locator("#login-password").FillAsync(BrowserFixture.Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Giriş yap" }).ClickAsync();
        await Expect(list.Range).ToHaveTextAsync("1–20 arası, 69 üründen");

        await list.Search.FillAsync("RLM-6204");
        await list.Search.PressAsync("Enter");
        await Expect(page).ToHaveURLAsync("/?search=RLM-6204");
        await Expect(list.Count).ToHaveTextAsync("1 ürün");

        await page.GetByRole(AriaRole.Link, new() { Name = "RLM-6204-2RS" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Rulman 6204 2RS");

        await page.GetByRole(AriaRole.Link, new() { Name = "Ürünler" }).ClickAsync();
        await Expect(list.Count).ToHaveTextAsync("69 ürün");

        await page.GetByRole(AriaRole.Button, new() { Name = "Çıkış yap" }).ClickAsync();
        await Expect(page).ToHaveURLAsync("/login?notice=signed-out");
    }

    // Blazor would fetch the next page and patch it into this one, and a script that arrives in a patch does
    // not run: the grid's own would be missing, and the circuit would end at the first thing that needs it.
    [Theory]
    [InlineData("/not-found", "Ana sayfaya dön")]
    [InlineData("/sign-out", "Vazgeç")]
    public async Task MessagePage_ShouldLeadToAListThatAnswers(string address, string wayOn)
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var page = visit.Page;
        await page.GotoAsync(address);

        await page.GetByRole(AriaRole.Link, new() { Name = wayOn }).ClickAsync();

        await Expect(page).ToHaveURLAsync("/");
        await visit.WaitForTheCircuitAsync();
        await ShouldAnswerAsync(page);
        visit.ShouldHaveNoComplaints();
    }

    // The endpoint refuses such a user before anything is rendered, so there is no circuit that could show more.
    [Fact]
    public async Task UserWithoutTheRole_ShouldGetNeitherAPageNorACircuit()
    {
        const string email = "browser-no-role@envanex.test";
        await IdentitySeeder.EnsureUserAsync(_fixture.Site.Services, email, BrowserFixture.Password);
        await using var visit = await _fixture.OpenAsync(_fixture.Site.Address);
        var page = visit.Page;
        await page.GotoAsync("/login");
        await page.Locator("#login-email").FillAsync(email);
        await page.Locator("#login-password").FillAsync(BrowserFixture.Password);

        await page.GetByRole(AriaRole.Button, new() { Name = "Giriş yap" }).ClickAsync();

        await Expect(page.GetByText("Bu sayfayı görüntüleme yetkiniz yok.")).ToBeVisibleAsync();

        (await page.GotoAsync($"/products/{Guid.CreateVersion7()}")).ShouldNotBeNull().Status.ShouldBe(403);
        await Expect(page.GetByText("Bu sayfayı görüntüleme yetkiniz yok.")).ToBeVisibleAsync();
        _fixture.Site.Circuits.Of(email).ShouldBeEmpty();
    }

    // A page that only looks alive has its rows and answers no click.
    private static async Task ShouldAnswerAsync(IPage page)
    {
        var list = new ProductListPage(page);
        await list.PageButton(2).ClickAsync();
        await Expect(page).ToHaveURLAsync("/?page=2");
        await Expect(list.Range).ToHaveTextAsync("21–40 arası, 69 üründen");
    }
}

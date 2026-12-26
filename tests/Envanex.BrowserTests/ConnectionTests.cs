using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// The connection between a page and its circuit: before it stands, while it is gone, and when a fault in the app
/// ends it.
/// </summary>
[Collection(BrowserCollection.Name)]
public sealed class ConnectionTests
{
    private readonly BrowserFixture _fixture;

    public ConnectionTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    // Blazor puts its own elements in the place of the first HTML when the connection stands. On a phone that takes
    // a second or two, and a reader who has a code to look up has begun to type by then.
    [Fact]
    public async Task Page_UsedBeforeItsConnectionStands_ShouldGoOnWithWhatItsReaderDid()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var connect = await HoldTheConnectionAsync(page);

        // An extension of the browser may put a button of its own among the page's. It is in the first HTML only, so
        // every control after it is one further down there.
        await page.AddInitScriptAsync(
            """
            new MutationObserver((_, observer) => {
                const filters = document.querySelector(".filters");

                if (filters) {
                    observer.disconnect();
                    filters.before(document.createElement("button"));
                }
            }).observe(document, { childList: true, subtree: true });
            """);

        await page.GotoAsync("/");
        await Expect(page.Locator(".products-head > button")).ToHaveCountAsync(1);
        await page.GetByRole(AriaRole.Radio, new() { Name = "Aktif" }).CheckAsync();
        await list.Search.PressSequentiallyAsync("KL");
        await Expect(page).ToHaveURLAsync("/");
        connect();

        await Expect(page).ToHaveURLAsync("/?search=KL&status=active");
        await Expect(page.Locator(".products-head > button")).ToHaveCountAsync(0);
        await Expect(list.Search).ToBeFocusedAsync();
        await list.Search.PressSequentiallyAsync("P-W4");
        await Expect(list.Search).ToHaveValueAsync("KLP-W4");
        await Expect(page).ToHaveURLAsync("/?search=KLP-W4&status=active");
        visit.ShouldHaveNoComplaints();
    }

    // The skip link gives the focus to main, which is no control of the page's.
    [Fact]
    public async Task SkipLink_UsedBeforeTheConnectionStands_ShouldStillHaveSkippedTheBar()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var page = visit.Page;
        var connect = await HoldTheConnectionAsync(page);

        await page.GotoAsync("/");
        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Main)).ToBeFocusedAsync();
        connect();

        await visit.WaitForTheCircuitAsync();
        await Expect(page.GetByRole(AriaRole.Main)).ToBeFocusedAsync();
        visit.ShouldHaveNoComplaints();
    }

    // The first HTML had no product to show. By the time its heading comes the reader is typing.
    [Fact]
    public async Task Product_ReadOnlyOnceTheConnectionStands_ShouldLeaveTheFocusToItsReader()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?search=RLM-6204-2RS");
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var product = "/products/" + await list.IdAsync(1);
        var connect = await HoldTheConnectionAsync(page);

        using (_fixture.Site.Database.GoDown())
        {
            await page.GotoAsync(product);
            await Expect(page.GetByText("Ürün şu an alınamıyor.")).ToBeVisibleAsync();
        }

        await list.Search.PressSequentiallyAsync("KL");

        using (_fixture.Site.Database.KeepEverybodyWaiting())
        {
            connect();
            await visit.WaitForTheCircuitAsync();
        }

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Rulman 6204 2RS");
        await Expect(list.Search).ToBeFocusedAsync();
        await Expect(list.Search).ToHaveValueAsync("KL");
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task Page_WhileItsConnectionIsGone_ShouldSaySoAndGoOnWhenItIsBack()
    {
        const string email = "browser-lost-connection@envanex.test";
        await _fixture.CreateReaderAsync(email);
        await using var line = Line.To(_fixture.Site.Address);
        await using var visit = await _fixture.OpenAsync(line.Address);
        await visit.SignInAsync(email, BrowserFixture.Password);
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Bağlantı koptu" });

        line.Cut();
        await Expect(dialog).ToBeVisibleAsync();
        await Axe.ShouldFindNothingAsync(page);

        line.Mend();
        await Expect(dialog).ToBeHiddenAsync(new() { Timeout = 30_000 });
        await list.PageButton(2).ClickAsync();
        await Expect(list.Range).ToHaveTextAsync("21–40 arası, 69 üründen");
    }

    // A bug is not caught on its way (ADR 0010). It ends the circuit, and the page has to say that it is not alive
    // any more.
    [Fact]
    public async Task Page_WhoseCircuitABugHasEnded_ShouldSaySoAndOfferANewStart()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var notice = page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Beklenmeyen bir hata oluştu." });
        await Expect(notice).ToBeHiddenAsync();

        using (_fixture.Site.Database.HaveABug())
        {
            await list.PageButton(3).ClickAsync();
            await Expect(notice).ToBeVisibleAsync();
        }

        await Axe.ShouldFindNothingAsync(page);
        await notice.GetByRole(AriaRole.Link, new() { Name = "Sayfayı yenile" }).ClickAsync();
        await Expect(notice).ToBeHiddenAsync();
        await Expect(list.Range).ToHaveTextAsync("41–60 arası, 69 üründen");
    }

    /// <summary>Lets the next page wait for its connection until the answer is called.</summary>
    private static async Task<Action> HoldTheConnectionAsync(IPage page)
    {
        var goesOn = new TaskCompletionSource();
        await page.RouteAsync("**/_blazor/negotiate*", async route =>
        {
            await goesOn.Task;
            await route.ContinueAsync();
        });

        return goesOn.SetResult;
    }
}

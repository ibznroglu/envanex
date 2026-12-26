using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// The product list in a browser: every click goes through the address, the back button undoes it, and the
/// server is asked once per answer. The products are the sample catalogue's.
/// </summary>
[Collection(BrowserCollection.Name)]
public sealed class ProductListTests
{
    // A list and how many there are.
    private const int QuestionsPerPage = 2;

    // The units and the currencies that the filters offer.
    private const int QuestionsForTheChoices = 2;

    private readonly BrowserFixture _fixture;

    public ProductListTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    // The list is read while the first HTML is made and carried over to the circuit in it. Without that, or
    // with a grid that asks on its own, the numbers here double.
    [Fact]
    public async Task List_ShouldAskTheDatabaseOncePerAnswer()
    {
        var before = _fixture.Site.Database.Questions;

        await using var visit = await _fixture.OpenAsReaderAsync();
        var list = new ProductListPage(visit.Page);
        await Expect(list.Count).ToHaveTextAsync("69 ürün");
        Asked().ShouldBe(QuestionsPerPage + QuestionsForTheChoices);

        await list.PageButton(2).ClickAsync();
        await Expect(list.Range).ToHaveTextAsync("21–40 arası, 69 üründen");
        Asked().ShouldBe(QuestionsPerPage);

        // The panel shows what the row already holds.
        await list.Row(3).ClickAsync();
        await Expect(list.Row(3)).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(list.PanelCode).ToHaveTextAsync(await list.Code(3).InnerTextAsync());
        Asked().ShouldBe(0);

        visit.ShouldHaveNoComplaints();

        int Asked()
        {
            var asked = _fixture.Site.Database.Questions - before;
            before += asked;

            return asked;
        }
    }

    // The panel shows the selected product, so the grid has to go on marking its row.
    [Fact]
    public async Task SelectedRow_ChosenOnceMore_ShouldStaySelected()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var code = await list.Code(2).InnerTextAsync();
        await list.Row(2).ClickAsync();
        await Expect(list.PanelCode).ToHaveTextAsync(code);

        await list.Row(2).ClickAsync();
        await page.Keyboard.PressAsync("Enter");

        // The grid answers one thing after the other. When its mark has moved on, it has heard of both.
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(list.Row(3)).ToHaveClassAsync(new Regex("rz-state-focused"));
        await Expect(list.Row(2)).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(list.PanelCode).ToHaveTextAsync(code);
        visit.ShouldHaveNoComplaints();
    }

    // The pager says at once what was asked for. The range stands beside the rows, and belongs to them.
    [Fact]
    public async Task Range_WhileTheNextPageIsOnItsWay_ShouldBeThatOfTheRowsThatAreThere()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var list = new ProductListPage(visit.Page);

        using (_fixture.Site.Database.KeepEverybodyWaiting())
        {
            await list.PageButton(2).ClickAsync();
            await Expect(list.PageButton(2)).ToHaveAttributeAsync("aria-current", "page");
            await Expect(list.Range).ToHaveTextAsync("1–20 arası, 69 üründen");
        }

        await Expect(list.Range).ToHaveTextAsync("21–40 arası, 69 üründen");
        visit.ShouldHaveNoComplaints();
    }

    // The site's limiter counts requests, and 7c sets its numbers by this one (roadmap, known gaps).
    [Fact]
    public async Task FirstVisit_ShouldMakeSixteenRequestsAtMost()
    {
        await using var visit = await _fixture.OpenWithTheReadersCookiesAsync();
        var requests = new ConcurrentQueue<string>();
        visit.Page.Request += (_, request) => Count(request.Url);
        visit.Page.WebSocket += (_, socket) => Count(socket.Url);

        await visit.Page.GotoAsync("/");
        await visit.WaitForTheCircuitAsync();
        await visit.Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        requests.ShouldContain(url => url.StartsWith("ws:", StringComparison.Ordinal), "Control: the circuit's own is among them.");
        requests.Count.ShouldBeLessThanOrEqualTo(16, string.Join('\n', requests));

        void Count(string url)
        {
            if (visit.BelongsToTheSite(url))
            {
                requests.Enqueue(url);
            }
        }
    }

    // The circuit renders the head once more when it starts. A preload that is still in it then makes the browser
    // ask again for a font that it has.
    [Fact]
    public async Task Fonts_ShouldBePreloadedByTheFirstHtmlOnly()
    {
        const string preloads = "link[rel=preload][as=font]";
        await using var visit = await _fixture.OpenAsReaderAsync();
        var page = visit.Page;
        var product = "/products/" + await new ProductListPage(page).IdAsync(1);

        foreach (var (address, faces) in new[] { ("/", 4), (product, 3) })
        {
            var html = await (await page.APIRequest.GetAsync(address)).TextAsync();
            html.Split("rel=\"preload\" href=\"fonts/").Length.ShouldBe(faces + 1, address);

            await page.GotoAsync(address);
            await visit.WaitForTheCircuitAsync();
            await Expect(page.Locator(preloads)).ToHaveCountAsync(2);
        }
    }

    // Each click is one step, and each step back is one list: a page that answers a new address with another
    // navigation never gets back.
    [Fact]
    public async Task Sorting_ShouldChangeTheAddress_AndTheBackButtonShouldUndoItStepByStep()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var price = page.GetByRole(AriaRole.Columnheader, new() { Name = "Liste fiyatı" });

        await price.ClickAsync();
        await Expect(page).ToHaveURLAsync("/?sort=price");
        await Expect(list.Code(1)).ToHaveTextAsync("KYS-TRG-450");
        await Expect(price).ToHaveAttributeAsync("aria-sort", "ascending");

        await price.ClickAsync();
        await Expect(page).ToHaveURLAsync("/?sort=-price");
        await Expect(list.Code(1)).ToHaveTextAsync("VNA-KRS-100");
        await Expect(price).ToHaveAttributeAsync("aria-sort", "descending");

        var before = _fixture.Site.Database.Questions;

        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync("/?sort=price");
        await Expect(list.Code(1)).ToHaveTextAsync("KYS-TRG-450");

        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync("/");
        await Expect(list.Code(1)).ToHaveTextAsync("AKU-12V-60AH");
        await Expect(price).Not.ToHaveAttributeAsync("aria-sort", "ascending");

        (_fixture.Site.Database.Questions - before).ShouldBe(2 * QuestionsPerPage);
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task Search_ShouldFollowTheTyping_AndBeOneStepForTheBackButton()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?page=3");
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));

        // Slow enough for the list to follow in between.
        await list.Search.PressSequentiallyAsync("RLM", new() { Delay = 400 });
        await Expect(page).ToHaveURLAsync("/?search=RLM");
        await Expect(list.Count).ToHaveTextAsync("3 ürün");

        // Whoever types goes on typing.
        await Expect(list.Search).ToBeFocusedAsync();
        await Expect(list.Search).ToHaveValueAsync("RLM");
        await list.Search.PressSequentiallyAsync("-6");
        await Expect(list.Count).ToHaveTextAsync("2 ürün");

        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync("/?page=3");
        await Expect(list.Search).ToHaveValueAsync("");
        await Expect(list.Range).ToHaveTextAsync("41–60 arası, 69 üründen");
        visit.ShouldHaveNoComplaints();
    }

    // A barcode scanner types a code and presses Enter, faster than the typing rests.
    [Fact]
    public async Task Search_FromAProductsPage_ShouldLeadToTheListOnEnter()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        await page.GotoAsync("/products/" + await list.IdAsync(1));
        await visit.WaitForTheCircuitAsync();

        await list.Search.FillAsync("KBL-CAT6-305");
        await list.Search.PressAsync("Enter");

        await Expect(page).ToHaveURLAsync("/?search=KBL-CAT6-305");
        await Expect(list.Count).ToHaveTextAsync("1 ürün");
        await Expect(list.PanelCode).ToHaveTextAsync("KBL-CAT6-305");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task Filters_ShouldAddUp_AndEachBeAStepBack()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?page=2");
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));

        // Another choice makes another list, and that one starts at its first page.
        await page.GetByRole(AriaRole.Radio, new() { Name = "Pasif" }).CheckAsync();
        await page.GetByLabel("Para birimi").SelectOptionAsync("EUR");
        await Expect(page).ToHaveURLAsync("/?status=inactive&currency=EUR");
        await Expect(list.Count).ToHaveTextAsync("2 ürün");

        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync("/?status=inactive");
        await Expect(list.Count).ToHaveTextAsync("4 ürün");
        await Expect(page.GetByLabel("Para birimi")).ToHaveValueAsync("");

        await page.GetByRole(AriaRole.Combobox, new() { Name = "Birim", Exact = true }).SelectOptionAsync("MT");
        await Expect(page.GetByText("Aradığınız gibi bir ürün yok.")).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Bütün ürünleri göster" }).ClickAsync();
        await Expect(list.Count).ToHaveTextAsync("69 ürün");
        visit.ShouldHaveNoComplaints();
    }

    // Whoever types and goes straight on to a filter has asked for both. The typing has not rested by then, so the
    // search comes after the filter and has to go on from it.
    [Fact]
    public async Task Filter_ChosenInTheMiddleOfTyping_ShouldKeepTheSearch()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));

        await list.Search.FillAsync("KLP");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Pasif" }).CheckAsync();

        await Expect(page).ToHaveURLAsync("/?search=KLP&status=inactive");
        await Expect(list.Count).ToHaveTextAsync("1 ürün");
        await Expect(list.Search).ToHaveValueAsync("KLP");
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task List_WhenTheDatabaseGoesDown_ShouldSaySoAndTryAgain()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));

        using (_fixture.Site.Database.GoDown())
        {
            await list.PageButton(3).ClickAsync();
            await Expect(page.GetByRole(AriaRole.Alert).GetByText("Ürünler şu an alınamıyor.")).ToBeVisibleAsync();
            await Expect(list.Rows).ToHaveCountAsync(0);
            await Axe.ShouldFindNothingAsync(page);
        }

        // The button goes away with the message, and the focus must not go with it.
        await page.GetByRole(AriaRole.Button, new() { Name = "Yeniden dene" }).ClickAsync();
        await Expect(list.Range).ToHaveTextAsync("41–60 arası, 69 üründen");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        visit.ShouldHaveNoComplaints();
    }

    // Nothing could be read for the first HTML either, so trying again has to bring the filters' choices too.
    [Fact]
    public async Task List_OpenedWhileTheDatabaseIsDown_ShouldBeWholeAfterTryingAgain()
    {
        await using var visit = await _fixture.OpenAsReaderAsync();
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var units = page.GetByRole(AriaRole.Combobox, new() { Name = "Birim", Exact = true }).Locator("option");

        using (_fixture.Site.Database.GoDown())
        {
            (await page.GotoAsync("/?status=active")).ShouldNotBeNull().Ok.ShouldBeTrue();
            await visit.WaitForTheCircuitAsync();
            await Expect(page.GetByText("Ürünler şu an alınamıyor.")).ToBeVisibleAsync();
            await Expect(units).ToHaveCountAsync(1);
        }

        await page.GetByRole(AriaRole.Button, new() { Name = "Yeniden dene" }).ClickAsync();
        await Expect(list.Count).ToHaveTextAsync("65 ürün");
        await Expect(units).ToHaveCountAsync(10);
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task Product_OpenedWhileTheDatabaseIsDown_ShouldSaySoAndTryAgain()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?search=RLM-6204-2RS", width: 390, height: 844);
        var page = visit.Page;
        var heading = page.GetByRole(AriaRole.Heading, new() { Level = 1 });

        using (_fixture.Site.Database.GoDown())
        {
            await page.GetByRole(AriaRole.Link, new() { Name = "RLM-6204-2RS" }).ClickAsync();
            await Expect(page.GetByRole(AriaRole.Alert).GetByText("Ürün şu an alınamıyor.")).ToBeVisibleAsync();
            await Expect(heading).ToBeFocusedAsync();
            await Axe.ShouldFindNothingAsync(page);
        }

        await page.GetByRole(AriaRole.Button, new() { Name = "Yeniden dene" }).ClickAsync();
        await Expect(heading).ToHaveTextAsync("Rulman 6204 2RS");
        await Expect(heading).ToBeFocusedAsync();
        visit.ShouldHaveNoComplaints();
    }

    // On a phone a row is a link. Coming back, the reader is where they were: on that page, at that row.
    [Fact]
    public async Task Phone_ComingBackFromAProduct_ShouldFindItsRowAgain()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?sort=-name&page=2", width: 390, height: 844);
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var row = list.Row(15).GetByRole(AriaRole.Link);
        var (code, name) = (await row.InnerTextAsync(), await list.Row(15).Locator(".row-name").InnerTextAsync());

        // Whoever does not see the new page is told of it: the focus goes to its heading, which comes with the
        // product and so after the page.
        using (_fixture.Site.Database.KeepEverybodyWaiting())
        {
            await row.ClickAsync();
            await Expect(page).ToHaveURLAsync(new Regex("/products/"));
        }

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(name);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        await Expect(page).ToHaveTitleAsync($"{name} · Envanex");

        await page.GetByRole(AriaRole.Link, new() { Name = "Ürünler" }).ClickAsync();
        await Expect(page).ToHaveURLAsync("/?sort=-name&page=2");
        await Expect(row).ToHaveTextAsync(code);
        await Expect(row).ToBeFocusedAsync();
        await Expect(row).ToBeInViewportAsync();
        visit.ShouldHaveNoComplaints();
    }

    // A product can be late, and so can the list on the way back. By then the reader may be somewhere else, on the way
    // back or in the search, and stays there.
    [Fact]
    public async Task Focus_ThatItsReaderHasMoved_ShouldNotFollowAPageThatIsLate()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?search=RLM", width: 820, height: 1180);
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var back = page.GetByRole(AriaRole.Link, new() { Name = "Ürünler" });

        using (_fixture.Site.Database.KeepEverybodyWaiting())
        {
            await list.Row(2).GetByRole(AriaRole.Link).ClickAsync();
            await back.FocusAsync();
        }

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeVisibleAsync();
        await Expect(back).ToBeFocusedAsync();

        using (_fixture.Site.Database.KeepEverybodyWaiting())
        {
            await page.Keyboard.PressAsync("Enter");
            await Expect(list.Search).ToBeVisibleAsync();
            await list.Search.FocusAsync();
        }

        await Expect(list.Rows).ToHaveCountAsync(3);
        await Expect(list.Search).ToBeFocusedAsync();
        visit.ShouldHaveNoComplaints();
    }

    // The arrow keys move a mark, not the focus, so the browser does not scroll along by itself. And Radzen
    // holds back the first Tab after an arrow key. Both are repaired in app.js.
    [Fact]
    public async Task Keyboard_ShouldReachEveryRowAndLeaveTheGridAtTheFirstTab()
    {
        await using var visit = await _fixture.OpenAsReaderAsync(height: 500);
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        await Expect(list.Row(20)).Not.ToBeInViewportAsync();

        await list.Grid.FocusAsync();

        for (var row = 1; row <= 20; row++)
        {
            await page.Keyboard.PressAsync("ArrowDown");
            await Expect(list.Row(row)).ToHaveClassAsync(new Regex("rz-state-focused"));
        }

        await Expect(list.Row(20)).ToBeInViewportAsync(new() { Ratio = 1 });
        await page.Keyboard.PressAsync("Enter");
        await Expect(list.PanelCode).ToHaveTextAsync(await list.Code(20).InnerTextAsync());

        await page.Keyboard.PressAsync("Tab");
        await Expect(list.Grid).Not.ToBeFocusedAsync();
        visit.ShouldHaveNoComplaints();
    }

    // A page without https has no clipboard to write to. The older way does it there.
    [Theory]
    [InlineData("the clipboard", "")]
    [InlineData("the older way", "delete Navigator.prototype.clipboard")]
    public async Task CopyButton_ShouldPutTheCodeOnTheClipboardAndSaySo(string way, string takeAway)
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?search=RLM-6204-2RS");
        var page = visit.Page;
        await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await page.EvaluateAsync($"() => {{ window.clipboard = navigator.clipboard; {takeAway} }}");
        var ask = page.GetByRole(AriaRole.Button, new() { Name = "Kodu kopyala" });

        await ask.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Kopyalandı" })).ToBeFocusedAsync();
        (await page.EvaluateAsync<string>("() => window.clipboard.readText()")).ShouldBe("RLM-6204-2RS", way);
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task CopyButton_WhenNothingWasCopied_ShouldNotSayThatItWas()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?search=RLM-6204-2RS");
        var page = visit.Page;
        await page.EvaluateAsync("() => { delete Navigator.prototype.clipboard; document.execCommand = () => (window.tried = true, false); }");

        await page.GetByRole(AriaRole.Button, new() { Name = "Kodu kopyala" }).ClickAsync();

        await page.WaitForFunctionAsync("() => window.tried");

        // At once, and not Playwright's own waiting: the wrong word would go away after two seconds as well.
        (await page.Locator("[data-copied]").CountAsync()).ShouldBe(0);
    }
}

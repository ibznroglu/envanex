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
        var stands = new TaskCompletionSource();
        await page.RouteAsync("**/_blazor/negotiate*", async route =>
        {
            await stands.Task;
            await route.ContinueAsync();
        });

        await page.GotoAsync("/");

        // As an extension of the browser may do it. Every control of the page is one further down the document then.
        await page.EvaluateAsync("() => document.body.prepend(document.createElement('button'))");
        await page.GetByRole(AriaRole.Radio, new() { Name = "Pasif" }).CheckAsync();
        await list.Search.PressSequentiallyAsync("KL");
        await Expect(page).ToHaveURLAsync("/");
        stands.SetResult();

        await Expect(page).ToHaveURLAsync("/?search=KL&status=inactive");
        await Expect(list.Count).ToHaveTextAsync("1 ürün");
        await Expect(list.Search).ToBeFocusedAsync();
        await list.Search.PressSequentiallyAsync("P-W4");
        await Expect(list.Search).ToHaveValueAsync("KLP-W4");
        await Expect(page).ToHaveURLAsync("/?search=KLP-W4&status=inactive");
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
}

using Microsoft.Playwright;
using Shouldly;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// What a reader needs who does not see the page well or has no mouse. The states that a test has to bring about,
/// such as a lost connection, are looked at where that is done.
/// </summary>
[Collection(BrowserCollection.Name)]
public sealed class AccessibilityTests
{
    private readonly BrowserFixture _fixture;

    public AccessibilityTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Theory]
    [InlineData("/", 1440)]
    [InlineData("/", 390)]
    [InlineData("/?search=kablo&status=active&sort=-price", 820)]
    [InlineData("/?search=no-such-product", 1440)]
    [InlineData(BrowserFixture.AProduct, 1440)]
    [InlineData(BrowserFixture.AProduct, 390)]
    [InlineData("/login?notice=session-ended", 1440)]
    [InlineData("/login", 390)]
    [InlineData("/sign-out", 1440)]
    [InlineData("/not-found", 390)]
    [InlineData("/Error", 1440)]
    public async Task Page_ShouldHaveNoFaultThatAProgramCanFind(string address, int width)
    {
        await using var visit = await _fixture.OpenPageAsync(address, width);

        await Axe.ShouldFindNothingAsync(visit.Page);
    }

    // Whoever goes through a page with the Tab key has to see where they are (WCAG 2.2, 2.4.7). An element draws the
    // ring itself, or its ::after does where the ring goes round more than the element.
    [Theory]
    [InlineData("/", 1440)]
    [InlineData("/", 390)]
    [InlineData(BrowserFixture.AProduct, 390)]
    [InlineData("/login", 1440)]
    [InlineData("/sign-out", 390)]
    public async Task Keyboard_ShouldShowItsRingAtEveryStop(string address, int width)
    {
        await using var visit = await _fixture.OpenPageAsync(address, width);
        var stops = new List<string>();

        while (await GoOnAsync() is { } stop)
        {
            stops.Add(stop);
        }

        stops.Count.ShouldBeGreaterThan(1, "Control: the keyboard went through the page.");
        stops.Where(stop => stop.EndsWith("no ring", StringComparison.Ordinal)).ShouldBeEmpty();

        // The next stop, or null when there is none that it has not been at.
        async Task<string?> GoOnAsync()
        {
            await visit.Page.Keyboard.PressAsync("Tab");

            return await visit.Page.EvaluateAsync<string?>(
                """
                () => {
                    const stop = document.activeElement;
                    window.stops ??= new Set([document.body]);

                    if (window.stops.has(stop)) {
                        return null;
                    }

                    window.stops.add(stop);
                    const hasRing = [getComputedStyle(stop), getComputedStyle(stop, "::after")]
                        .some(style => style.outlineStyle !== "none" && parseFloat(style.outlineWidth) >= 2);

                    return `${stop.outerHTML.slice(0, 80)}: ${hasRing ? "a ring" : "no ring"}`;
                }
                """);
        }
    }

    // A browser can show every page in the reader's own colours. A drawing keeps the ones that it names, and on a black
    // page the logo's blue triangle would be hard to see.
    [Fact]
    public async Task Triangles_InTheReadersOwnColours_ShouldHaveTheColourOfTheTextAroundThem()
    {
        await using var visit = await _fixture.OpenPageAsync("/");
        (await LikeTheTextAsync()).ShouldBe("false false false false", "Control: two in the logo, two in the dialog for a lost connection.");

        await visit.Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });

        (await LikeTheTextAsync()).ShouldBe("true true true true");

        Task<string> LikeTheTextAsync() => visit.Page.EvaluateAsync<string>(
            """
            () => [...document.querySelectorAll(".brand-out, .brand-in, .reconnect-out, .reconnect-in")]
                .map(triangle => getComputedStyle(triangle))
                .map(({ fill, color }) => fill === color)
                .join(" ")
            """);
    }

    // Blazor follows links by itself in the circuit, and to a place on the same page it scrolls without taking the
    // focus along. Then the next Tab is back at the bar, and the link has skipped nothing.
    [Fact]
    public async Task SkipLink_ShouldBeTheFirstStop_AndLeadPastTheBar()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?page=2");
        var (page, list) = (visit.Page, new ProductListPage(visit.Page));
        var link = page.GetByRole(AriaRole.Link, new() { Name = "İçeriğe geç" });

        await page.Keyboard.PressAsync("Tab");
        await Expect(link).ToBeFocusedAsync();
        await Expect(link).ToBeInViewportAsync(new() { Ratio = 1 });

        await page.Keyboard.PressAsync("Enter");
        await Expect(page.GetByRole(AriaRole.Main)).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Tab");
        await Expect(page.GetByRole(AriaRole.Main).Locator(":focus")).ToHaveCountAsync(1);

        // Still the same list, and it still answers.
        await list.PageButton(3).ClickAsync();
        await Expect(list.Range).ToHaveTextAsync("41–60 arası, 69 üründen");
        visit.ShouldHaveNoComplaints();
    }

    // The link leaves the place that it leads to in the address. Reloaded or gone back to, that address has a fragment
    // before the link adds its own, and an address with two of them leads nowhere.
    [Fact]
    public async Task SkipLink_AtTheAddressThatItLeavesBehind_ShouldLeadThereAgain()
    {
        await using var visit = await _fixture.OpenAsReaderAsync("/?page=2#main-content");
        var page = visit.Page;
        var (link, main) = (page.GetByRole(AriaRole.Link, new() { Name = "İçeriğe geç" }), page.GetByRole(AriaRole.Main));

        for (var use = 1; use <= 2; use++)
        {
            await Expect(link).ToHaveAttributeAsync("href", "./?page=2#main-content");

            // Not by the Tab key: the browser starts at the place that the address names, which is past the link.
            await link.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Expect(main).ToBeFocusedAsync();
            await Expect(page).ToHaveURLAsync("/?page=2#main-content");
        }

        visit.ShouldHaveNoComplaints();
    }
}

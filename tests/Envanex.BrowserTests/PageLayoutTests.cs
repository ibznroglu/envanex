using Envanex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Shouldly;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// Every page at every width that a screen has, with ordinary letters and with letters twice as large. A window that
/// is zoomed to 200 % is one of half its width, so the narrow ones stand for that as well.
/// </summary>
[Collection(BrowserCollection.Name)]
public sealed class PageLayoutTests
{
    private static readonly (int Width, int Height)[] Windows =
    [
        .. new[] { 320, 360, 390, 480, 568, 640, 768, 820, 1024, 1199, 1200, 1366, 1440, 1920, 2560 }.Select(width => (width, 900)),
    ];

    private static readonly (int Width, int Height)[] PhonesHeldSideways = [(568, 320), (667, 375), (844, 390), (932, 430)];

    private const string TooWide =
        """
        () => {
            const { scrollWidth, clientWidth } = document.documentElement;

            return scrollWidth > clientWidth ? [`${scrollWidth - clientWidth} px too wide`] : [];
        }
        """;

    private readonly BrowserFixture _fixture;

    public PageLayoutTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    // Nothing sticks out sideways, so nobody has to scroll in two directions to read a line (WCAG 2.2, 1.4.10).
    [Theory]
    [InlineData("/")]
    [InlineData("/?sort=-code&page=2")]
    [InlineData("/?search=no-such-product")]
    [InlineData(BrowserFixture.AProduct)]
    [InlineData("/login?notice=session-ended")]
    [InlineData("/sign-out")]
    [InlineData("/not-found")]
    [InlineData("/Error")]
    public async Task Page_InAnyWindow_ShouldNotScrollSideways(string address)
    {
        await using var visit = await _fixture.OpenPageAsync(address);
        await using var largeLetters = await _fixture.OpenPageAsync(address, largeLetters: true);

        (await FindAsync(visit.Page, Windows, TooWide)).ShouldBeEmpty();
        (await FindAsync(largeLetters.Page, Windows, TooWide)).ShouldBeEmpty("With letters twice as large.");
        visit.ShouldHaveNoComplaints();
    }

    // There is little room above and below then. The page still has to show what it is for, and the way on.
    [Theory]
    [InlineData("/", "Çıkış yap")]
    [InlineData(BrowserFixture.AProduct, "Çıkış yap")]
    [InlineData("/login", "Giriş yap")]
    [InlineData("/sign-out", "Oturumu kapat")]
    [InlineData("/not-found", "Ana sayfaya dön")]
    [InlineData("/Error", "Ana sayfaya dön")]
    public async Task Page_OnAPhoneHeldSideways_ShouldShowItsButtonInTheFirstScreen(string address, string button)
    {
        await using var visit = await _fixture.OpenPageAsync(address, isPhone: true);

        var faults = await FindAsync(visit.Page, PhonesHeldSideways, TooWide);
        faults.ShouldBeEmpty();

        foreach (var (width, height) in PhonesHeldSideways)
        {
            await visit.Page.SetViewportSizeAsync(width, height);
            await Expect(visit.Page.Locator(".button").GetByText(button)).ToBeInViewportAsync(new() { Ratio = 1 });
        }
    }

    // The demo account's bar is the fullest one.
    [Fact]
    public async Task Bar_InAnyWindow_ShouldHaveRoomForItsParts()
    {
        const string email = "browser-full-bar@envanex.test";
        await _fixture.CreateReaderAsync(email);

        using (var scope = _fixture.Site.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
            var user = (await users.FindByEmailAsync(email)).ShouldNotBeNull();
            (await users.AddClaimAsync(user, DemoAccountMarker.CreateClaim())).Succeeded.ShouldBeTrue();
        }

        await using var visit = await _fixture.OpenAsync(_fixture.Site.Address);
        await visit.SignInAsync(email, BrowserFixture.Password);
        await Expect(visit.Page.Locator(".bar .demo-badge")).ToBeVisibleAsync();

        var crowded = await FindAsync(
            visit.Page,
            Windows,
            """
            () => {
                const bar = document.querySelector(".bar");
                const { paddingLeft, paddingRight } = getComputedStyle(bar);
                const [left, right] = [parseFloat(paddingLeft), bar.clientWidth - parseFloat(paddingRight)];
                const parts = [...bar.children].filter(part => part.getClientRects().length > 0)
                    .map(part => ({ name: part.className, box: part.getBoundingClientRect(), isCut: part.scrollWidth > part.clientWidth + 1 }));

                return [
                    ...parts.filter(({ box, isCut }) => isCut || box.left < left - 1 || box.right > right + 1).map(({ name }) => `${name} has no room`),
                    ...parts.flatMap((one, index) => parts.slice(index + 1)
                        .filter(({ box }) => one.box.right > box.left + 1 && box.right > one.box.left + 1 && one.box.bottom > box.top + 1 && box.bottom > one.box.top + 1)
                        .map(other => `${one.name} lies over ${other.name}`)),
                ];
            }
            """);

        crowded.ShouldBeEmpty();
    }

    private static async Task<List<string>> FindAsync(IPage page, (int Width, int Height)[] windows, string faults)
    {
        var found = new List<string>();

        foreach (var (width, height) in windows)
        {
            await page.SetViewportSizeAsync(width, height);
            found.AddRange((await page.EvaluateAsync<string[]>(faults)).Select(fault => $"{width} x {height}: {fault}"));
        }

        return found;
    }
}

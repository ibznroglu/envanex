using System.Collections.Concurrent;
using Microsoft.Playwright;
using Shouldly;

namespace Envanex.BrowserTests;

/// <summary>One browser window with its own cookies, which keeps everything that its console complains about.</summary>
internal sealed class Visit : IAsyncDisposable
{
    private readonly ConcurrentQueue<string> _complaints = new();
    private readonly string _site;

    private Visit(IPage page, string siteAddress)
    {
        Page = page;
        _site = new Uri(siteAddress).Authority;
        Watch(page);
    }

    public IPage Page { get; }

    public static async Task<Visit> OpenAsync(IBrowser browser, BrowserNewContextOptions options)
        => new(await (await browser.NewContextAsync(options)).NewPageAsync(), options.BaseURL!);

    /// <summary>Another tab of the same window, with the same cookies.</summary>
    public async Task<IPage> OpenTabAsync(string address)
    {
        var tab = await Page.Context.NewPageAsync();
        Watch(tab);
        await tab.GotoAsync(address);

        return tab;
    }

    public async Task SignInAsync(string email, string password)
    {
        await Page.GotoAsync("/login");
        await Page.Locator("#login-email").FillAsync(email);
        await Page.Locator("#login-password").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Giriş yap" }).ClickAsync();
        await WaitForTheCircuitAsync();
    }

    public Task WaitForTheCircuitAsync() => WaitForTheCircuitAsync(Page);

    /// <summary>
    /// Waits until the page answers. It can be read and clicked before that, but a click that comes before the
    /// circuit is lost, so a test that did not wait would fail now and then.
    /// </summary>
    /// <remarks>Blazor hangs an element's handlers on it under this name once its circuit has rendered it.</remarks>
    public static async Task WaitForTheCircuitAsync(IPage page)
        => await page.WaitForFunctionAsync(
            "() => Object.keys(document.querySelector('#product-search') ?? {}).some(key => key.startsWith('_blazorEvents'))");

    /// <summary>
    /// Whether an address is one of the site's. A virus scanner can put a script of its own into every page that the
    /// machine's browsers load, and what that script asks for or complains about is not the site's doing.
    /// </summary>
    public bool BelongsToTheSite(string address) => !Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Authority == _site;

    /// <summary>No script failed and no file was missing while the window was open.</summary>
    public void ShouldHaveNoComplaints() => _complaints.ShouldBeEmpty();

    public async ValueTask DisposeAsync() => await Page.Context.DisposeAsync();

    private void Watch(IPage page)
    {
        page.Console += (_, message) =>
        {
            // Of the warnings only this one: it means a file that was fetched for nothing. The others come and go
            // with the browser's version.
            var isComplaint = message.Type == "error"
                || (message.Type == "warning" && message.Text.Contains("preload", StringComparison.Ordinal));

            if (isComplaint && BelongsToTheSite(message.Location))
            {
                _complaints.Enqueue(message.Text);
            }
        };
        page.PageError += (_, error) => _complaints.Enqueue(error);
    }
}

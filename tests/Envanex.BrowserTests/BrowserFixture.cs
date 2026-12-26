using Envanex.Application.Authentication;
using Envanex.Infrastructure.Identity;
using Envanex.Infrastructure.Persistence;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Testcontainers.MsSql;

namespace Envanex.BrowserTests;

/// <summary>
/// What every browser test stands on: a database with the sample catalogue, the site on a real port, and a
/// real browser.
/// </summary>
/// <remarks>
/// The browser is one that the machine has: Edge comes with Windows, and Chrome is on GitHub's Ubuntu images.
/// Playwright's own browsers would be a download of their own, on every machine and in every CI run.
/// </remarks>
public sealed class BrowserFixture : IAsyncLifetime
{
    /// <summary>Stands in a test's address for the product with the longest name: its id is another one in every run.</summary>
    public const string AProduct = "/products/{id}";

    public const string ReaderEmail = "browser-reader@envanex.test";
    public const string Password = "Envanex-Tarayici-Parola-1";

    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowser? _browserWithLargeLetters;
    private string _readersCookies = null!;
    private Guid _aProduct;

    /// <summary>The site with the times that ship, for every test that does not wait for a session to end.</summary>
    internal Site Site { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using (var context = new EnvanexDbContext(
            new DbContextOptionsBuilder<EnvanexDbContext>().UseSqlServer(_container.GetConnectionString()).Options))
        {
            await context.Database.MigrateAsync();
        }

        var identityOptions = new DbContextOptionsBuilder<EnvanexIdentityDbContext>();
        identityOptions.UseEnvanexIdentitySqlServer(_container.GetConnectionString());

        await using (var context = new EnvanexIdentityDbContext(identityOptions.Options))
        {
            await context.Database.MigrateAsync();
        }

        Site = StartSite(new Dictionary<string, string?> { ["SampleCatalogue:Enabled"] = "true" });

        using (var scope = Site.Services.CreateScope())
        {
            var products = scope.ServiceProvider.GetRequiredService<EnvanexDbContext>().Products;
            _aProduct = await products.Where(product => product.Code == "KLP-W4-40-60").Select(product => product.Id).SingleAsync();
        }

        _playwright = await Playwright.CreateAsync();
        _browser = await LaunchAsync();

        await CreateReaderAsync(ReaderEmail);
        await using var visit = await OpenAsync(Site.Address);
        await visit.SignInAsync(ReaderEmail, Password);
        _readersCookies = await visit.Page.Context.StorageStateAsync();
    }

    public async Task DisposeAsync()
    {
        // Each part may be missing when the one before it failed to start.
        foreach (var browser in new[] { _browser, _browserWithLargeLetters })
        {
            if (browser is not null)
            {
                await browser.DisposeAsync();
            }
        }

        _playwright?.Dispose();

        if (Site is not null)
        {
            await Site.DisposeAsync();
        }

        await _container.DisposeAsync();
    }

    /// <summary>A second site on the same database, with settings of its own.</summary>
    internal Site StartSite(IReadOnlyDictionary<string, string?> settings) => Site.Start(_container.GetConnectionString(), settings);

    /// <summary>A user who may read.</summary>
    internal async Task<Guid> CreateReaderAsync(string email)
    {
        await IdentitySeeder.EnsureRoleAsync(Site.Services, EnvanexRoles.Viewer);
        var id = await IdentitySeeder.EnsureUserAsync(Site.Services, email, Password);
        await IdentitySeeder.EnsureUserInRoleAsync(Site.Services, email, EnvanexRoles.Viewer);

        return id;
    }

    /// <summary>A browser window of its own, with nobody signed in.</summary>
    internal Task<Visit> OpenAsync(string siteAddress, int width = 1440, int height = 900, bool runsScripts = true)
        => OpenAsync(_browser, siteAddress, width, height, cookies: null, runsScripts);

    /// <summary>The same with the shared reader signed in. No page is open yet.</summary>
    internal Task<Visit> OpenWithTheReadersCookiesAsync(int width = 1440, int height = 900)
        => OpenAsync(_browser, Site.Address, width, height, _readersCookies);

    /// <summary>A window in which the shared reader is signed in, at <paramref name="address"/> and connected.</summary>
    internal async Task<Visit> OpenAsReaderAsync(string address = "/", int width = 1440, int height = 900)
    {
        var visit = await OpenWithTheReadersCookiesAsync(width, height);
        await visit.Page.GotoAsync(address);
        await visit.WaitForTheCircuitAsync();

        return visit;
    }

    /// <summary>
    /// Any page as its reader finds it: signed in, except on the login page, which sends a signed-in user on.
    /// </summary>
    /// <param name="address">The page; <see cref="AProduct"/> for a product's own.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="largeLetters">
    /// Whether the reader has asked for letters twice as large. That is a setting of the browser and not of the
    /// page: the stylesheets' widths count in it as well.
    /// </param>
    /// <param name="isPhone">Whether the reader has a finger for a pointer, which some styles ask for.</param>
    internal async Task<Visit> OpenPageAsync(string address, int width = 1440, bool largeLetters = false, bool isPhone = false)
    {
        ArgumentNullException.ThrowIfNull(address);

        var browser = largeLetters ? _browserWithLargeLetters ??= await LaunchAsync("--blink-settings=defaultFontSize=32") : _browser;
        var isLogin = address.StartsWith("/login", StringComparison.Ordinal);
        var visit = await OpenAsync(browser, Site.Address, width, height: 900, isLogin ? null : _readersCookies, isPhone: isPhone);
        var answer = await visit.Page.GotoAsync(address == AProduct ? $"/products/{_aProduct}" : address);

        if (answer?.Ok != true)
        {
            throw new InvalidOperationException($"{address} answered {answer?.Status}.");
        }

        if (await visit.Page.Locator("#product-search").CountAsync() > 0)
        {
            await visit.WaitForTheCircuitAsync();
        }

        await visit.Page.EvaluateAsync("() => document.fonts.ready");

        return visit;
    }

    private static Task<Visit> OpenAsync(
        IBrowser browser,
        string siteAddress,
        int width,
        int height,
        string? cookies,
        bool runsScripts = true,
        bool isPhone = false)
        => Visit.OpenAsync(browser, new()
        {
            BaseURL = siteAddress,
            HasTouch = isPhone,
            IsMobile = isPhone,
            JavaScriptEnabled = runsScripts,
            Locale = "tr-TR",
            StorageState = cookies,
            ViewportSize = new() { Width = width, Height = height },
        });

    // The site is all that the browser finds. What a virus scanner or the browser itself would ask for elsewhere fails
    // at once, so the tests take the same time on any network, and without one.
    private Task<IBrowser> LaunchAsync(params string[] arguments)
        => _playwright.Chromium.LaunchAsync(new()
        {
            Args = ["--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1", .. arguments],
            Channel = OperatingSystem.IsWindows() ? "msedge" : "chrome",
        });
}

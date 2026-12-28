using System.Net;
using System.Text.RegularExpressions;
using Envanex.Application.Authentication;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Domain.ValueObjects;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Components.Products;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The product list and a product's own page as the first HTML holds them: what a reader sees before the
/// circuit starts, and all that one without a script ever gets. What happens after that is the browser tests'
/// business.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class ProductPagesTests : IAsyncLifetime
{
    private const string TestEmail = "product-pages@envanex.test";
    private const string TestPassword = "Envanex-Test-Parola-1";

    private static readonly string WebDirectory = Path.Combine(StyleSheetTests.SolutionDirectory, "src", "Envanex.Web");

    private readonly SqlServerFixture _fixture;

    public ProductPagesTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();

        var services = _fixture.WebApplicationFactory.Services;
        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);
        await IdentitySeeder.EnsureUserAsync(services, TestEmail, TestPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(services, TestEmail, EnvanexRoles.Viewer);
    }

    // No other class expects products of this one.
    public Task DisposeAsync() => _fixture.ResetAsync();

    [Fact]
    public async Task List_ShouldHoldItsProductsInTheFirstHtml()
    {
        await SeedThreeAsync();

        var body = await ReadAsync("/");

        Codes(body).ShouldBe("BOLT-1 PIPE-2 WIRE-3");
        body.ShouldContain("<p class=\"products-count\" role=\"status\"");
        body.ShouldContain("3 ürün<");

        // The panel beside the list shows the first product, and that row is the selected one.
        SelectedRow().Matches(body).ShouldHaveSingleItem().Value.ShouldContain("BOLT-1");
        LabelCode().Match(body).Groups["code"].Value.ShouldBe("BOLT-1");
    }

    [Theory]
    [InlineData("/?search=pipe", "PIPE-2")]
    [InlineData("/?status=inactive", "WIRE-3")]
    [InlineData("/?unit=MT", "PIPE-2 WIRE-3")]
    [InlineData("/?currency=USD", "PIPE-2")]
    [InlineData("/?sort=-name", "WIRE-3 PIPE-2 BOLT-1")]
    [InlineData("/?unit=MT&status=active", "PIPE-2")]
    [InlineData("/?status=gone&sort=weight&page=abc&colour=red", "BOLT-1 PIPE-2 WIRE-3")]
    [InlineData("/?status=active&status=inactive", "BOLT-1 PIPE-2")]
    public async Task List_ShouldShowWhatItsAddressSays(string address, string codes)
    {
        await SeedThreeAsync();

        Codes(await ReadAsync(address)).ShouldBe(codes);
    }

    [Fact]
    public async Task List_ShouldShowItsAddressInItsControls()
    {
        await SeedThreeAsync();

        var body = await ReadAsync("/?search=e&status=active&unit=MT&currency=USD&sort=-price");

        body.ShouldContain("value=\"e\"");
        CheckedRadioText().Match(body).Groups["text"].Value.ShouldBe("Aktif");
        SelectedOption().Matches(body).Select(match => match.Groups["value"].Value).ShouldBe(["-price", "MT", "USD"]);
        SortedHeading().Matches(body).ShouldHaveSingleItem().Value.ShouldContain("descending");
    }

    // An address can outlive the last product of a unit. The list is empty then, and its filters have to say why.
    [Fact]
    public async Task List_NarrowedDownByWhatIsNoChoice_ShouldShowItInItsControlsAllTheSame()
    {
        await SeedManyAsync(1);

        var body = await ReadAsync("/?unit=barrel&currency=EUR");

        body.ShouldContain("Aradığınız gibi bir ürün yok.");
        SelectedOption().Matches(body).Select(match => match.Groups["value"].Value).ShouldBe(["code", "BARREL", "EUR"]);
    }

    [Fact]
    public async Task List_OnItsSecondPage_ShouldMarkThatPageInThePager()
    {
        await SeedManyAsync(ProductListAddress.PageSize + 3);

        var body = await ReadAsync("/?page=2");

        Codes(body).ShouldBe("EQ-21 EQ-22 EQ-23");
        body.ShouldContain("21–23 arası, 23 üründen");
        CurrentPage().Matches(body).ShouldHaveSingleItem().Groups["label"].Value.ShouldBe("2. sayfaya git");
    }

    // Opened by its address, and not reached through the pager. The pager then has to find its numbers by itself.
    [Theory]
    [InlineData(1, "[1] 2 3 4 5")]
    [InlineData(6, "4 5 [6] 7 8")]
    [InlineData(9, "5 6 7 8 [9]")]
    public async Task List_OnAnyPage_ShouldShowTheNumbersAroundIt(int page, string numbers)
    {
        await SeedManyAsync((8 * ProductListAddress.PageSize) + 1);

        var body = await ReadAsync($"/?page={page}");

        string.Join(' ', PageNumber().Matches(body).Select(match =>
            match.Value.Contains("aria-current=\"page\"", StringComparison.Ordinal) ? $"[{match.Groups["number"].Value}]" : match.Groups["number"].Value))
            .ShouldBe(numbers);
    }

    [Fact]
    public async Task List_BeyondItsLastPage_ShouldGoToTheLastPage()
    {
        await SeedManyAsync(ProductListAddress.PageSize + 3);
        using var client = await SignInAsync();

        using var response = await client.GetAsync("/?search=equal&page=9");

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        new Uri(new Uri("http://localhost"), response.Headers.Location.ShouldNotBeNull())
            .PathAndQuery.ShouldBe("/?search=equal&page=2");
    }

    [Fact]
    public async Task List_WithNothingToShow_ShouldSayWhichNothingItIs()
    {
        (await ReadAsync("/")).ShouldContain("Henüz ürün yok.");

        await SeedThreeAsync();
        var body = await ReadAsync("/?search=no+such+product");

        body.ShouldContain("Aradığınız gibi bir ürün yok.");
        body.ShouldContain("Bütün ürünleri göster</a>");
        body.ShouldNotContain("Henüz ürün yok.");
    }

    [Fact]
    public async Task Product_ShouldHaveAPageOfItsOwn()
    {
        var id = (await SeedThreeAsync())["PIPE-2"];

        var body = await ReadAsync($"/products/{id}");

        LabelCode().Match(body).Groups["code"].Value.ShouldBe("PIPE-2");
        Heading().Matches(body).ShouldHaveSingleItem().Groups["text"].Value.ShouldBe("Heading of the pipe");
        body.ShouldContain("<title>Heading of the pipe · Envanex</title>");
        body.ShouldContain("0,0185\u00a0$");
        body.ShouldContain("75,5 metre");
    }

    [Fact]
    public async Task Product_ThatDoesNotExist_ShouldAnswer404WithTheNotFoundPage()
    {
        using var client = await SignInAsync();

        using var response = await client.GetAsync($"/products/{Guid.CreateVersion7()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("id=\"not-found-message\"");
    }

    // A page of the circuit brings the circuit's script and styles, and a page outside it neither: Radzen's
    // script alone is several times the size of a login page.
    [Theory]
    [InlineData("/", true)]
    [InlineData("/login", false)]
    [InlineData("/not-found", false)]
    [InlineData("/Error", false)]
    [InlineData("/sign-out", false)]
    public async Task Page_ShouldBringWhatTheCircuitNeedsOnlyIfItRunsThere(string path, bool inTheCircuit)
    {
        using var client = path == "/login" ? CookieAuthHelper.CreateNonRedirectingClient(_fixture.WebApplicationFactory) : await SignInAsync();
        var body = await client.GetStringAsync(path);

        body.Contains("<!--Blazor:{\"type\":\"server\"", StringComparison.Ordinal).ShouldBe(inTheCircuit);
        body.Contains("<script src=\"_content/Radzen.Blazor/", StringComparison.Ordinal).ShouldBe(inTheCircuit);
        body.Contains("<link rel=\"stylesheet\" href=\"data-grid.", StringComparison.Ordinal).ShouldBe(inTheCircuit);
        body.Contains("<dialog id=\"components-reconnect-modal\"", StringComparison.Ordinal).ShouldBe(inTheCircuit);
    }

    // The app has its own styles for Radzen's grid instead of a Radzen theme, so a Radzen that renames a class
    // would leave a part of the grid without a look, and nothing else would say so.
    [Fact]
    public async Task Grid_ShouldStillHaveTheClassesThatItsStylesName()
    {
        // Set while something happens, which the first HTML does not show.
        string[] inTheCircuitOnly = ["rz-state-focused", "rz-datatable-loading", "rz-datatable-loading-content"];

        await SeedManyAsync((2 * ProductListAddress.PageSize) + 1);
        var bodies = await ReadAsync("/?page=2") + await ReadAsync("/?sort=-name");
        var rendered = ClassAttribute().Matches(bodies).SelectMany(match => match.Groups["names"].Value.Split(' ')).ToHashSet();

        var styled = new[] { Path.Combine("wwwroot", "data-grid.css"), Path.Combine("Components", "Pages", "ProductList.razor.css") }
            .SelectMany(file => RadzenClass().Matches(File.ReadAllText(Path.Combine(WebDirectory, file))))
            .Select(match => match.Groups["name"].Value)
            .Distinct()
            .ToArray();

        styled.Length.ShouldBeGreaterThan(15, "Control: the pattern must see the styles.");
        styled.Except(inTheCircuitOnly).Except(rendered).ShouldBeEmpty();
    }

    private Task<HttpClient> SignInAsync() => CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, TestEmail, TestPassword);

    private async Task<string> ReadAsync(string address)
    {
        using var client = await SignInAsync();

        // Decoded because the renderer writes the Turkish letters as character references.
        return WebUtility.HtmlDecode(await client.GetStringAsync(address));
    }

    private static string Codes(string body) => string.Join(' ', RowLink().Matches(body).Select(match => match.Groups["code"].Value));

    private async Task<Dictionary<string, Guid>> SeedThreeAsync()
    {
        await using var context = _fixture.CreateDbContext();
        var piece = UnitOfMeasure.Create("ADT", "adet", null, 1m).Value;
        var metre = UnitOfMeasure.Create("MT", "metre", null, 1m).Value;
        context.UnitOfMeasures.AddRange(piece, metre);

        Product[] products =
        [
            Create("BOLT-1", "A bolt", piece, 6.85m, Currency.TRY, 40m),
            Create("PIPE-2", "Heading of the pipe", metre, 0.0185m, Currency.USD, 75.5m),
            Create("WIRE-3", "Wire", metre, 12m, Currency.EUR, 1m),
        ];
        products[2].Deactivate();
        context.Products.AddRange(products);
        await context.SaveChangesAsync();

        return products.ToDictionary(product => product.Code, product => product.Id);
    }

    private async Task SeedManyAsync(int count)
    {
        await using var context = _fixture.CreateDbContext();
        var unit = UnitOfMeasure.Create("ADT", "adet", null, 1m).Value;
        context.UnitOfMeasures.Add(unit);
        context.Products.AddRange(Enumerable.Range(1, count).Select(number => Create($"EQ-{number:00}", "equal", unit, 1m, Currency.TRY, 1m)));
        await context.SaveChangesAsync();
    }

    private static Product Create(string code, string name, UnitOfMeasure unit, decimal price, Currency currency, decimal reorderPoint)
        => Product.Create(code, name, unit.Id, Money.Of(price, currency).Value, Quantity.Of(reorderPoint).Value).Value;

    [GeneratedRegex("<h1[^>]*>(?<text>[^<]*)</h1>")]
    private static partial Regex Heading();

    [GeneratedRegex("<a class=\"row-link\"[^>]*>(?<code>[^<]*)</a>")]
    private static partial Regex RowLink();

    [GeneratedRegex("<tr[^>]*aria-selected=\"true\"[^>]*>.*?</tr>", RegexOptions.Singleline)]
    private static partial Regex SelectedRow();

    [GeneratedRegex("<p class=\"label-code [^\"]*\"[^>]*>(?<code>[^<]*)</p>")]
    private static partial Regex LabelCode();

    [GeneratedRegex("<input type=\"radio\"[^>]* checked[^>]*>\\s*<span[^>]*>(?<text>[^<]*)</span>")]
    private static partial Regex CheckedRadioText();

    [GeneratedRegex("<option value=\"(?<value>[^\"]+)\"[^>]* selected")]
    private static partial Regex SelectedOption();

    [GeneratedRegex("<th[^>]*aria-sort=\"[^\"]*\"[^>]*>")]
    private static partial Regex SortedHeading();

    [GeneratedRegex("<button[^>]*aria-current=\"page\"[^>]*aria-label=\"(?<label>[^\"]*)\"|<button[^>]*aria-label=\"(?<label>[^\"]*)\"[^>]*aria-current=\"page\"")]
    private static partial Regex CurrentPage();

    [GeneratedRegex("<button[^>]*class=\"rz-pager-page [^>]*>\\s*(?<number>[0-9]+)\\s*</button>")]
    private static partial Regex PageNumber();

    [GeneratedRegex("class=\"(?<names>[^\"]*)\"")]
    private static partial Regex ClassAttribute();

    [GeneratedRegex(@"\.(?<name>rzi?-[a-z-]+)")]
    private static partial Regex RadzenClass();
}

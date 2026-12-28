using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Domain.ValueObjects;
using Envanex.Infrastructure.Persistence.Repositories;
using Envanex.IntegrationTests.Fixtures;
using Shouldly;

namespace Envanex.IntegrationTests.Persistence;

/// <summary>
/// The product list's query against a real database: every filter, every order, and pages that together
/// hold each product exactly once.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ProductPageTests : IAsyncLifetime
{
    private static readonly GetProductListQuery FirstPage = new() { Skip = 0, Take = 20 };

    private readonly SqlServerFixture _fixture;

    public ProductPageTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();

        await using var context = _fixture.CreateDbContext();

        // The names are in another order than the codes, so no order can pass for another one.
        var piece = UnitOfMeasure.Create("ADT", "piece", null, 1m).Value;
        var kilogram = UnitOfMeasure.Create("KG", "a kilogram", null, 1m).Value;
        var metre = UnitOfMeasure.Create("MT", "metre", null, 1m).Value;
        context.UnitOfMeasures.AddRange(piece, kilogram, metre);

        var inactive = Create("D-4", @"belt 1\2", piece, 9m, Currency.TRY, 3m);
        inactive.Deactivate();

        context.Products.AddRange(
            Create("A-1", "washer", piece, 5m, Currency.TRY, 4m),
            Create("B-2", "bolt 50% zinc", kilogram, 0.0185m, Currency.USD, 1m),
            Create("C-3", "bolt", piece, 100m, Currency.EUR, 2.5m),
            inactive);

        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData(ProductSortField.Code, "A-1 B-2 C-3 D-4")]
    [InlineData(ProductSortField.Name, "D-4 C-3 B-2 A-1")]
    [InlineData(ProductSortField.UnitOfMeasure, "B-2 A-1 C-3 D-4")]
    [InlineData(ProductSortField.ReorderPoint, "B-2 C-3 D-4 A-1")]

    // By currency first: 100 EUR and 9 TRY have no order between them that a reader could use.
    [InlineData(ProductSortField.ListPrice, "C-3 A-1 D-4 B-2")]
    public async Task GetPageAsync_ShouldPutTheProductsInTheAskedOrder(ProductSortField field, string codes)
    {
        var page = await ReadAsync(FirstPage with { SortBy = field });

        Codes(page).ShouldBe(codes);
        page.TotalCount.ShouldBe(4);
    }

    // The same order from its other end, products that the field leaves equal included.
    [Theory]
    [InlineData(ProductSortField.Code, "D-4 C-3 B-2 A-1")]
    [InlineData(ProductSortField.Name, "A-1 B-2 C-3 D-4")]
    [InlineData(ProductSortField.UnitOfMeasure, "D-4 C-3 A-1 B-2")]
    [InlineData(ProductSortField.ReorderPoint, "A-1 D-4 C-3 B-2")]
    [InlineData(ProductSortField.ListPrice, "B-2 D-4 A-1 C-3")]
    public async Task GetPageAsync_Descending_ShouldTurnTheOrderRound(ProductSortField field, string codes)
        => Codes(await ReadAsync(FirstPage with { SortBy = field, Descending = true })).ShouldBe(codes);

    [Theory]
    [InlineData("bolt", "B-2 C-3")]
    [InlineData("C-", "C-3")]
    [InlineData("nothing", "")]

    // What a reader types is text, and never a pattern: to LIKE these mean "any text", "any letter" and "one of these".
    [InlineData("%", "B-2")]
    [InlineData("_", "")]
    [InlineData("[a-z]", "")]
    [InlineData(@"\", "D-4")]
    public async Task GetPageAsync_WithASearch_ShouldFindItInTheCodeAndInTheName(string search, string codes)
    {
        var page = await ReadAsync(FirstPage with { Search = search });

        Codes(page).ShouldBe(codes);
        page.TotalCount.ShouldBe(page.Items.Count);
    }

    // Longer than any code, and still looked for in the codes as in the names.
    [Fact]
    public async Task GetPageAsync_WithAWholeLongNameForASearch_ShouldFindIt()
    {
        var name = string.Join(' ', Enumerable.Repeat("clamp", 13));
        name.Length.ShouldBeGreaterThan(Product.CodeMaxLength);

        await using (var context = _fixture.CreateDbContext())
        {
            var set = UnitOfMeasure.Create("SET", "set", null, 1m).Value;
            context.UnitOfMeasures.Add(set);
            context.Products.Add(Create("E-5", name, set, 1m, Currency.TRY, 1m));
            await context.SaveChangesAsync();
        }

        Codes(await ReadAsync(FirstPage with { Search = name })).ShouldBe("E-5");
    }

    [Fact]
    public async Task GetPageAsync_WithFilters_ShouldReturnOnlyWhatMatchesAllOfThem()
    {
        Codes(await ReadAsync(FirstPage with { IsActive = true })).ShouldBe("A-1 B-2 C-3");
        Codes(await ReadAsync(FirstPage with { IsActive = false })).ShouldBe("D-4");
        Codes(await ReadAsync(FirstPage with { UnitOfMeasureCode = "ADT" })).ShouldBe("A-1 C-3 D-4");
        Codes(await ReadAsync(FirstPage with { CurrencyCode = "TRY" })).ShouldBe("A-1 D-4");

        var all = await ReadAsync(FirstPage with { UnitOfMeasureCode = "ADT", CurrencyCode = "TRY", IsActive = true, Search = "wash" });

        Codes(all).ShouldBe("A-1");
        all.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetPageAsync_ShouldReadEveryColumnOfARow()
    {
        var product = (await ReadAsync(FirstPage with { Search = "B-2" })).Items.ShouldHaveSingleItem();

        product.Id.ShouldNotBe(Guid.Empty);
        product.Name.ShouldBe("bolt 50% zinc");
        product.UnitOfMeasureName.ShouldBe("a kilogram");
        product.ListPriceAmount.ShouldBe(0.0185m);
        product.ListPriceCurrency.ShouldBe("USD");
        product.ReorderPoint.ShouldBe(1m);
        product.IsActive.ShouldBeTrue();
    }

    // Without the code as the last key the database may order equal rows differently on every read, and a
    // product can then be on two pages or on none.
    [Fact]
    public async Task GetPageAsync_PageByPage_ShouldReturnEachProductOnce()
    {
        await using (var context = _fixture.CreateDbContext())
        {
            var box = UnitOfMeasure.Create("BOX", "box", null, 1m).Value;
            context.UnitOfMeasures.Add(box);
            context.Products.AddRange(Enumerable.Range(1, 21).Select(number => Create($"EQ-{number:00}", "equal", box, 1m, Currency.TRY, 1m)));
            await context.SaveChangesAsync();
        }

        var byName = FirstPage with { Search = "equal", SortBy = ProductSortField.Name, Descending = true, Take = 10 };
        var pages = new[]
        {
            await ReadAsync(byName),
            await ReadAsync(byName with { Skip = 10 }),
            await ReadAsync(byName with { Skip = 20 }),
        };

        pages.Select(page => page.Items.Count).ShouldBe([10, 10, 1]);
        pages.Select(page => page.TotalCount).ShouldBe([21, 21, 21]);
        pages.SelectMany(page => page.Items).Select(product => product.Code)
            .ShouldBe(Enumerable.Range(1, 21).Reverse().Select(number => $"EQ-{number:00}"));

        // Beyond the end there is nothing, and the count still says how many there are.
        var beyond = await ReadAsync(byName with { Skip = 30 });
        beyond.Items.ShouldBeEmpty();
        beyond.TotalCount.ShouldBe(21);
    }

    [Fact]
    public async Task GetFiltersAsync_ShouldOfferOnlyWhatAProductHas()
    {
        await using var context = _fixture.CreateDbContext();

        var filters = await new ProductReadRepository(context).GetFiltersAsync();

        // By name, and without the metre, which no product is kept in.
        filters.Units.ShouldBe([new ProductUnitDto("KG", "a kilogram"), new ProductUnitDto("ADT", "piece")]);
        filters.CurrencyCodes.ShouldBe(["EUR", "TRY", "USD"]);
    }

    private static Product Create(string code, string name, UnitOfMeasure unit, decimal price, Currency currency, decimal reorderPoint)
        => Product.Create(code, name, unit.Id, Money.Of(price, currency).Value, Quantity.Of(reorderPoint).Value).Value;

    private static string Codes(ProductPageDto page) => string.Join(' ', page.Items.Select(product => product.Code));

    private async Task<ProductPageDto> ReadAsync(GetProductListQuery query)
    {
        await using var context = _fixture.CreateDbContext();

        return await new ProductReadRepository(context).GetPageAsync(query);
    }
}

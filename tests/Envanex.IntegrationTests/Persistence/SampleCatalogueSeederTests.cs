using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Domain.ValueObjects;
using Envanex.Infrastructure.Persistence.SampleData;
using Envanex.IntegrationTests.Blazor;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Components.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Envanex.IntegrationTests.Persistence;

/// <summary>
/// The example products: whether a boot adds them, what a second boot leaves alone, and whether the set has
/// what the pages are tried with.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class SampleCatalogueSeederTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public SampleCatalogueSeederTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();

    // No other class asks for these products, and one that counts its own must not find them.
    public Task DisposeAsync() => _fixture.ResetAsync();

    // What ships adds nothing to anyone's database until an environment asks for it.
    [Fact]
    public void AppSettings_SampleCatalogueEnabled_ShouldDefaultToFalse()
    {
        var section = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(StyleSheetTests.SolutionDirectory, "src", "Envanex.Web", "appsettings.json"), optional: false)
            .Build()
            .GetSection(SampleCatalogueOptions.SectionName);

        section.Exists().ShouldBeTrue("Control: the switch is named in appsettings.json.");
        section.Get<SampleCatalogueOptions>().ShouldNotBeNull().Enabled.ShouldBeFalse();
    }

    [Fact]
    public async Task Boot_WithoutTheSwitch_ShouldAddNothing()
    {
        await BootAsync([]);

        await using var context = _fixture.CreateDbContext();
        (await context.Products.CountAsync()).ShouldBe(0);
        (await context.UnitOfMeasures.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Boot_WithTheSwitch_ShouldAddTheWholeCatalogue()
    {
        await BootEnabledAsync();

        await using var context = _fixture.CreateDbContext();
        var products = await context.Products.AsNoTracking().ToListAsync();
        var unitCodes = await context.UnitOfMeasures.AsNoTracking().ToDictionaryAsync(unit => unit.Id, unit => unit.Code);

        unitCodes.Values.ShouldBe(SampleCatalogue.Units.Select(unit => unit.Code), ignoreOrder: true);
        products
            .Select(product => new SampleProduct(
                product.Code,
                product.Name,
                unitCodes[product.UnitOfMeasureId],
                product.ListPrice.Amount,
                product.ListPrice.Currency.Code,
                product.ReorderPoint.Value,
                product.IsActive))
            .ShouldBe(SampleCatalogue.Products, ignoreOrder: true);
    }

    [Fact]
    public async Task SecondBoot_ShouldAddWhatIsMissingAndChangeNothingElse()
    {
        const string edited = "RLM-6204-2RS";
        const string deleted = "RLM-6308-ZZ";

        await BootEnabledAsync();

        await using (var context = _fixture.CreateDbContext())
        {
            var product = await context.Products.SingleAsync(row => row.Code == edited);
            product.UpdatePrice(Money.Of(1m, Currency.EUR).Value).IsSuccess.ShouldBeTrue();
            context.Products.Remove(await context.Products.SingleAsync(row => row.Code == deleted));
            await context.SaveChangesAsync();
        }

        await BootEnabledAsync();

        await using var after = _fixture.CreateDbContext();
        (await after.Products.CountAsync()).ShouldBe(SampleCatalogue.Products.Count);
        (await after.UnitOfMeasures.CountAsync()).ShouldBe(SampleCatalogue.Units.Count);
        (await after.Products.AnyAsync(row => row.Code == deleted)).ShouldBeTrue();
        (await after.Products.SingleAsync(row => row.Code == edited)).ListPrice.Amount.ShouldBe(1m);
    }

    // The row below is one that the app cannot write, since every code is kept in capitals. It is a sample's code to the
    // database and none to the seeder, so the save meets the unique index. The units of the same boot go back with it.
    [Fact]
    public async Task Boot_WhoseSaveFails_ShouldNotStartAndLeaveNothingBehind()
    {
        var unit = UnitOfMeasure.Create("OWN", "own", null, 1m).Value;

        await using (var context = _fixture.CreateDbContext())
        {
            context.UnitOfMeasures.Add(unit);
            context.Products.Add(Product.Create("RLM-6204-2RS", "own", unit.Id, Money.Of(1m, Currency.TRY).Value, Quantity.Of(1m).Value).Value);
            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync("UPDATE Products SET Code = LOWER(Code)");
        }

        await Should.ThrowAsync<DbUpdateException>(BootEnabledAsync);

        await using var after = _fixture.CreateDbContext();
        (await after.UnitOfMeasures.Select(row => row.Code).ToListAsync()).ShouldBe(["OWN"]);
        (await after.Products.CountAsync()).ShouldBe(1);
    }

    // What SampleCatalogue's remarks promise. A set without one of these would still seed, and the page that
    // has to cope with it would be looked at without it.
    [Fact]
    public void Catalogue_ShouldHoldTheCasesThatThePagesHaveToCopeWith()
    {
        var products = SampleCatalogue.Products;

        products.Count.ShouldBeGreaterThan(3 * ProductListAddress.PageSize, "The pager needs more than three pages.");
        products.Select(product => product.CurrencyCode).Distinct().Count().ShouldBe(3);
        products.ShouldContain(product => decimal.Round(product.ListPrice, 2) != product.ListPrice);
        products.ShouldContain(product => decimal.Truncate(product.ReorderPoint) != product.ReorderPoint);
        products.ShouldContain(product => product.Name.Length > 60);
        products.ShouldContain(product => product.Code.Length > 20);
        products.ShouldContain(product => !product.IsActive);
    }

    private Task BootEnabledAsync() => BootAsync(new Dictionary<string, string?>
    {
        [$"{SampleCatalogueOptions.SectionName}:{nameof(SampleCatalogueOptions.Enabled)}"] = "true",
    });

    // The host itself, not the seeder's method: a seeder that no boot calls would pass otherwise.
    private async Task BootAsync(Dictionary<string, string?> settings)
    {
        await using var factory = new EnvanexWebApplicationFactory(_fixture.ConnectionString, "Testing", settings);
        using var client = factory.CreateClient();
    }
}

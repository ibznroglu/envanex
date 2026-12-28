using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Envanex.Infrastructure.Persistence.SampleData;

/// <summary>
/// Adds <see cref="SampleCatalogue"/> at host start when <c>SampleCatalogue:Enabled</c> is true, so that
/// a new installation and the public demo have products to show.
/// </summary>
/// <remarks>
/// <para>
/// A boot adds the units and products whose code is missing and changes none that exists, so a sample
/// that someone has edited stays edited. With the switch off it adds nothing and removes nothing: once
/// there is a stock ledger, a movement may point to a product.
/// </para>
/// <para>
/// What one boot adds is one transaction. Not handled: two boots at once that both find samples missing.
/// The loser fails on the unique index of the code, and the next boot finds nothing to add. Production is
/// a single instance, so the limit is recorded rather than handled, as it is for the demo account.
/// </para>
/// </remarks>
public static class SampleCatalogueSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();

        if (!scope.ServiceProvider.GetRequiredService<IOptions<SampleCatalogueOptions>>().Value.Enabled)
        {
            return;
        }

        var context = scope.ServiceProvider.GetRequiredService<EnvanexDbContext>();

        var unitCodes = SampleCatalogue.Units.Select(unit => unit.Code).ToList();
        Dictionary<string, Guid> unitIds = await context.UnitOfMeasures
            .AsNoTracking()
            .Where(unit => unitCodes.Contains(unit.Code))
            .ToDictionaryAsync(unit => unit.Code, unit => unit.Id, ct);

        foreach (var sample in SampleCatalogue.Units.Where(unit => !unitIds.ContainsKey(unit.Code)))
        {
            var unit = UnitOfMeasure.Create(sample.Code, sample.Name, baseUnitId: null, conversionFactor: 1m).Value;
            context.UnitOfMeasures.Add(unit);
            unitIds.Add(unit.Code, unit.Id);
        }

        var productCodes = SampleCatalogue.Products.Select(product => product.Code).ToList();
        List<string> existing = await context.Products
            .Where(product => productCodes.Contains(product.Code))
            .Select(product => product.Code)
            .ToListAsync(ct);

        foreach (var sample in SampleCatalogue.Products.ExceptBy(existing, product => product.Code))
        {
            var product = Product.Create(
                sample.Code,
                sample.Name,
                unitIds[sample.UnitCode],
                Money.Of(sample.ListPrice, Currency.Of(sample.CurrencyCode).Value).Value,
                Quantity.Of(sample.ReorderPoint).Value).Value;

            if (!sample.IsActive)
            {
                product.Deactivate();
            }

            context.Products.Add(product);
        }

        await context.SaveChangesAsync(ct);
    }
}

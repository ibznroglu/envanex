using Envanex.Application.Products.DTOs;

namespace Envanex.Web.Components.Products;

/// <summary>
/// What the pages say about one product. The list has it in its rows and the product's own page reads it,
/// and both show it with the same component.
/// </summary>
public sealed record ProductSummary(
    Guid Id,
    string Code,
    string Name,
    string Unit,
    decimal ListPrice,
    string CurrencyCode,
    decimal ReorderPoint,
    bool IsActive)
{
    public string Price => ProductText.Price(ListPrice, CurrencyCode);

    public static ProductSummary From(ProductListDto product)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ProductSummary(
            product.Id,
            product.Code,
            product.Name,
            product.UnitOfMeasureName,
            product.ListPriceAmount,
            product.ListPriceCurrency,
            product.ReorderPoint,
            product.IsActive);
    }

    public static ProductSummary From(ProductDetailDto product)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ProductSummary(
            product.Id,
            product.Code,
            product.Name,
            product.UnitOfMeasureName,
            product.ListPriceAmount,
            product.ListPriceCurrency,
            product.ReorderPoint,
            product.IsActive);
    }
}

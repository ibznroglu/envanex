namespace Envanex.Application.Products.Queries;

/// <summary>
/// Asks for one page of the product list: the products that match every filter that is set, in one total
/// order. Products that the chosen field leaves equal follow each other by code, which is unique, so no
/// product is on two pages and none is on no page. Descending is the same order read from its other end.
/// </summary>
public sealed record GetProductListQuery
{
    /// <summary>The most products that one page may hold, as on the REST datasource.</summary>
    public const int MaxTake = 100;

    /// <summary>The most products that may stand before a page, as on the REST datasource.</summary>
    public const int MaxSkip = 10_000;

    /// <summary>
    /// A part of the code or of the name, whatever the case and the marks of its letters: "celik" is a part of
    /// "Çelik halat". Null or blank for every product.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>Only the active products, only the inactive ones, or null for both.</summary>
    public bool? IsActive { get; init; }

    /// <summary>The code of a unit of measure, or null for every unit.</summary>
    public string? UnitOfMeasureCode { get; init; }

    /// <summary>The code of a list price's currency, or null for every currency.</summary>
    public string? CurrencyCode { get; init; }

    public ProductSortField SortBy { get; init; }

    public bool Descending { get; init; }

    public required int Skip { get; init; }

    public required int Take { get; init; }
}

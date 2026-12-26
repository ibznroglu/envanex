namespace Envanex.Application.Products.Queries;

/// <summary>
/// What the product list can be sorted by. The type is the allowlist: a field that is not here cannot be
/// asked for.
/// </summary>
public enum ProductSortField
{
    Code,
    Name,

    /// <summary>
    /// By currency first, then by amount: without an exchange rate, amounts in two currencies have no order.
    /// </summary>
    ListPrice,
    UnitOfMeasure,
    ReorderPoint,
}

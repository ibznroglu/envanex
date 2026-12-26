namespace Envanex.Application.Products.DTOs;

/// <summary>One page of the product list.</summary>
/// <param name="Items">The page's products, already read: nothing in it goes back to the database.</param>
/// <param name="TotalCount">How many products match, on every page together.</param>
public sealed record ProductPageDto(IReadOnlyList<ProductListDto> Items, int TotalCount);

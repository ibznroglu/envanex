namespace Envanex.Application.Products.DTOs;

/// <summary>What the product list can be narrowed down to: only what at least one product has.</summary>
public sealed record ProductListFiltersDto(IReadOnlyList<ProductUnitDto> Units, IReadOnlyList<string> CurrencyCodes);

/// <summary>A unit of measure that products are kept in.</summary>
public sealed record ProductUnitDto(string Code, string Name);

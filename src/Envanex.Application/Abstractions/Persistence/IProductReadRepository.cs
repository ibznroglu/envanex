using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;

namespace Envanex.Application.Abstractions.Persistence;

public interface IProductReadRepository
{
    IQueryable<ProductListDto> GetAll();
    Task<ProductPageDto> GetPageAsync(GetProductListQuery query, CancellationToken ct = default);
    Task<ProductListFiltersDto> GetFiltersAsync(CancellationToken ct = default);
    Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
}

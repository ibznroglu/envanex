using Envanex.Application.Abstractions.Messaging;
using Envanex.Application.Abstractions.Persistence;
using Envanex.Application.Products.DTOs;
using Envanex.Domain.Common;

namespace Envanex.Application.Products.Queries;

public sealed class GetProductListFiltersQueryHandler : IQueryHandler<GetProductListFiltersQuery, ProductListFiltersDto>
{
    private readonly IProductReadRepository _productReadRepository;

    public GetProductListFiltersQueryHandler(IProductReadRepository productReadRepository)
    {
        _productReadRepository = productReadRepository;
    }

    public async Task<Result<ProductListFiltersDto>> HandleAsync(GetProductListFiltersQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return Result.Success(await _productReadRepository.GetFiltersAsync(ct));
    }
}

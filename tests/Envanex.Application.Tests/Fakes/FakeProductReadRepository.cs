using Envanex.Application.Abstractions.Persistence;
using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;

namespace Envanex.Application.Tests.Fakes;

public sealed class FakeProductReadRepository : IProductReadRepository
{
    private readonly List<ProductDetailDto> _details = [];
    private readonly List<ProductListDto> _list = [];

    /// <summary>What <see cref="GetPageAsync"/> answers, whatever it is asked.</summary>
    public ProductPageDto Page { get; set; } = new([], 0);

    /// <summary>What <see cref="GetFiltersAsync"/> answers.</summary>
    public ProductListFiltersDto Filters { get; set; } = new([], []);

    /// <summary>The questions that reached the repository, in order.</summary>
    public List<GetProductListQuery> PageQueries { get; } = [];

    public void SeedDetail(ProductDetailDto dto)
    {
        _details.Add(dto);
    }

    public void SeedList(ProductListDto dto)
    {
        _list.Add(dto);
    }

    public IQueryable<ProductListDto> GetAll()
    {
        return _list.AsQueryable();
    }

    public Task<ProductPageDto> GetPageAsync(GetProductListQuery query, CancellationToken ct = default)
    {
        PageQueries.Add(query);
        return Task.FromResult(Page);
    }

    public Task<ProductListFiltersDto> GetFiltersAsync(CancellationToken ct = default)
    {
        return Task.FromResult(Filters);
    }

    public Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        ProductDetailDto? dto = _details.FirstOrDefault(d => d.Id == id);
        return Task.FromResult(dto);
    }
}

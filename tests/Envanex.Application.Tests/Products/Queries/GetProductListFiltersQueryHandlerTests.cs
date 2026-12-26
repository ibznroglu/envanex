using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;
using Envanex.Application.Tests.Fakes;
using Shouldly;

namespace Envanex.Application.Tests.Products.Queries;

public class GetProductListFiltersQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnWhatTheProductsHave()
    {
        var readRepository = new FakeProductReadRepository
        {
            Filters = new ProductListFiltersDto([new ProductUnitDto("KG", "kg")], ["TRY"]),
        };

        var result = await new GetProductListFiltersQueryHandler(readRepository).HandleAsync(new GetProductListFiltersQuery());

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(readRepository.Filters);
    }
}

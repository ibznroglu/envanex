using Envanex.Application.Products;
using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;
using Envanex.Application.Tests.Fakes;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.ValueObjects;
using Shouldly;

namespace Envanex.Application.Tests.Products.Queries;

public class GetProductListQueryHandlerTests
{
    private static readonly GetProductListQuery FirstPage = new() { Skip = 0, Take = 20 };

    private static readonly ProductListDto SomeProduct = new()
    {
        Id = Guid.CreateVersion7(),
        Code = "PRD001",
        Name = "Test Product",
        UnitOfMeasureName = "Adet",
        ListPriceAmount = 100m,
        ListPriceCurrency = "TRY",
        ReorderPoint = 10m,
        IsActive = true,
    };

    private readonly FakeProductReadRepository _readRepository = new();
    private readonly GetProductListQueryHandler _handler;

    public GetProductListQueryHandlerTests()
    {
        _handler = new GetProductListQueryHandler(_readRepository);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnTheRepositorysPageForTheQuestionAsItWasAsked()
    {
        _readRepository.Page = new ProductPageDto([SomeProduct], 41);
        var query = FirstPage with
        {
            Search = "vida",
            IsActive = true,
            UnitOfMeasureCode = "KG",
            CurrencyCode = "USD",
            SortBy = ProductSortField.ListPrice,
            Descending = true,
            Skip = 40,
        };

        var result = await _handler.HandleAsync(query);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(_readRepository.Page);
        _readRepository.PageQueries.ShouldHaveSingleItem().ShouldBe(query);
    }

    // Refused, and not answered with the nearest page that is allowed: the caller would take another page
    // for the one it asked for.
    [Theory]
    [InlineData(-1, 20)]
    [InlineData(GetProductListQuery.MaxSkip + 1, 20)]
    [InlineData(0, 0)]
    [InlineData(0, GetProductListQuery.MaxTake + 1)]
    public async Task HandleAsync_WithAPageOutsideTheBounds_ShouldRefuseItUnasked(int skip, int take)
    {
        var result = await _handler.HandleAsync(new GetProductListQuery { Skip = skip, Take = take });

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ProductListErrors.PageOutOfRange);
        _readRepository.PageQueries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(GetProductListQuery.MaxSkip, GetProductListQuery.MaxTake)]
    public async Task HandleAsync_WithAPageOnTheBounds_ShouldAskForIt(int skip, int take)
    {
        var result = await _handler.HandleAsync(new GetProductListQuery { Skip = skip, Take = take });

        result.IsSuccess.ShouldBeTrue();
        _readRepository.PageQueries.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task HandleAsync_WithAnUnknownCurrency_ShouldSaySo()
    {
        var result = await _handler.HandleAsync(FirstPage with { CurrencyCode = "XYZ" });

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CurrencyErrors.InvalidCode);
        _readRepository.PageQueries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("  vida ", "vida")]
    [InlineData("   ", null)]
    [InlineData("", null)]
    [InlineData(null, null)]

    // What a copy brings along and nobody sees: a zero-width space, a mark for the direction, a soft hyphen.
    [InlineData("VNA-KRS-100\u200b", "VNA-KRS-100")]
    [InlineData("\u200eVNA\u00ad-KRS-100 \u200e", "VNA-KRS-100")]
    [InlineData("\u200e", null)]
    public async Task HandleAsync_ShouldSearchForTheTextThatAReaderSees(string? typed, string? searched)
    {
        await _handler.HandleAsync(FirstPage with { Search = typed });

        _readRepository.PageQueries.ShouldHaveSingleItem().Search.ShouldBe(searched);
    }

    [Fact]
    public async Task HandleAsync_WithASearchLongerThanAnyName_ShouldFindNothingWithoutAsking()
    {
        _readRepository.Page = new ProductPageDto([SomeProduct], 1);

        // Control: one letter fewer could be a name, so that one is asked for.
        await _handler.HandleAsync(FirstPage with { Search = new string('a', Product.NameMaxLength) });
        _readRepository.PageQueries.Count.ShouldBe(1);

        var result = await _handler.HandleAsync(FirstPage with { Search = new string('a', Product.NameMaxLength + 1) });

        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldBeEmpty();
        result.Value.TotalCount.ShouldBe(0);
        _readRepository.PageQueries.Count.ShouldBe(1);
    }
}

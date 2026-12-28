using System.Globalization;
using Envanex.Application.Abstractions.Messaging;
using Envanex.Application.Abstractions.Persistence;
using Envanex.Application.Products.DTOs;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Common;
using Envanex.Domain.ValueObjects;

namespace Envanex.Application.Products.Queries;

public sealed class GetProductListQueryHandler : IQueryHandler<GetProductListQuery, ProductPageDto>
{
    private readonly IProductReadRepository _productReadRepository;

    public GetProductListQueryHandler(IProductReadRepository productReadRepository)
    {
        _productReadRepository = productReadRepository;
    }

    public async Task<Result<ProductPageDto>> HandleAsync(GetProductListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        // Refused, not clamped, as on the REST datasource (ADR 0006): an answer to another question than
        // the one that was asked looks like a right answer.
        if (query.Skip is < 0 or > GetProductListQuery.MaxSkip || query.Take is < 1 or > GetProductListQuery.MaxTake)
        {
            return Result.Failure<ProductPageDto>(ProductListErrors.PageOutOfRange);
        }

        if (query.CurrencyCode is not null && Currency.Of(query.CurrencyCode).IsFailure)
        {
            return Result.Failure<ProductPageDto>(CurrencyErrors.InvalidCode);
        }

        string search = VisibleText(query.Search);

        // Longer than any code and any name, so nothing can hold it and the database is not asked.
        if (search.Length > Product.NameMaxLength)
        {
            return Result.Success(new ProductPageDto([], 0));
        }

        var page = await _productReadRepository.GetPageAsync(
            query with { Search = search.Length == 0 ? null : search }, ct);

        return Result.Success(page);
    }

    /// <summary>
    /// The searched text without the characters that nobody sees, which come along when a code is copied from
    /// a web page or a message. The database would look for some of them and pass over others.
    /// </summary>
    private static string VisibleText(string? search)
        => string.Concat((search ?? string.Empty).Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.Format)).Trim();
}

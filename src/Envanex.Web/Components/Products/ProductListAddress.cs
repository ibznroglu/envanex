using System.Globalization;
using Envanex.Application.Products.Queries;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;

namespace Envanex.Web.Components.Products;

/// <summary>
/// What the product list shows, in the words of its address: the search, the filters, the order and the
/// page.
/// </summary>
/// <remarks>
/// The address is the one place where this state lives. A list can therefore be reloaded, sent to someone,
/// and returned to from a product, and it is still the same list. Anyone can write an address, so what this
/// class does not understand it reads as not said.
/// </remarks>
public sealed record ProductListAddress
{
    public const int PageSize = 20;

    public const string SearchParameter = "search";
    public const string StatusParameter = "status";
    public const string UnitParameter = "unit";
    public const string CurrencyParameter = "currency";
    public const string SortParameter = "sort";
    public const string PageParameter = "page";

    public const string ActiveStatus = "active";
    public const string InactiveStatus = "inactive";

    /// <summary>The last page that <see cref="GetProductListQuery.MaxSkip"/> leaves room for.</summary>
    public const int LastPage = (GetProductListQuery.MaxSkip / PageSize) + 1;

    /// <summary>The products that the pages up to the last one hold. A longer list goes on, but no page shows it.</summary>
    public const int MaxProducts = LastPage * PageSize;

    private const char DescendingMark = '-';

    private static readonly (ProductSortField Field, string Name)[] SortNames =
    [
        (ProductSortField.Code, "code"),
        (ProductSortField.Name, "name"),
        (ProductSortField.ListPrice, "price"),
        (ProductSortField.UnitOfMeasure, "unit"),
        (ProductSortField.ReorderPoint, "reorder-point"),
    ];

    /// <summary>The searched text, trimmed; null when nothing is searched for.</summary>
    public string? Search { get; init; }

    /// <summary>Only active products, only inactive ones, or null for both.</summary>
    public bool? IsActive { get; init; }

    /// <summary>A unit's code, in capitals as every code is kept, or null for every unit.</summary>
    public string? Unit { get; init; }

    /// <summary>A currency's code, or null for every currency.</summary>
    public string? Currency { get; init; }

    public ProductSortField Sort { get; init; }

    public bool Descending { get; init; }

    /// <summary>The page, counted from 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Whether the list is narrowed down by anything.</summary>
    public bool IsFiltered => Search is not null || IsActive is not null || Unit is not null || Currency is not null;

    /// <summary>Reads the values of the address's parameters, each null when the address does not have it.</summary>
    public static ProductListAddress Read(
        string? search,
        string? status,
        string? unit,
        string? currency,
        string? sort,
        string? page)
    {
        var (field, descending) = ReadSort(sort);

        return new ProductListAddress
        {
            Search = Text(search),
            IsActive = status switch
            {
                ActiveStatus => true,
                InactiveStatus => false,
                _ => null,
            },
            Unit = Text(unit) is { Length: <= UnitOfMeasure.CodeMaxLength } code ? code.ToUpperInvariant() : null,
            Currency = Domain.ValueObjects.Currency.Of(currency ?? string.Empty) is { IsSuccess: true } known ? known.Value.Code : null,
            Sort = field,
            Descending = descending,
            Page = int.TryParse(page, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? Math.Clamp(number, 1, LastPage)
                : 1,
        };
    }

    /// <summary>Reads a whole address, such as the one the browser is at.</summary>
    public static ProductListAddress FromUri(string uri)
    {
        ArgumentNullException.ThrowIfNull(uri);

        var query = QueryHelpers.ParseQuery(new Uri(uri).Query);

        return Read(
            First(SearchParameter),
            First(StatusParameter),
            First(UnitParameter),
            First(CurrencyParameter),
            First(SortParameter),
            First(PageParameter));

        // As [SupplyParameterFromQuery] does it when an address says something twice.
        string? First(string name) => query.TryGetValue(name, out var values) ? values[0] : null;
    }

    /// <summary>
    /// The address, relative to the application's root. It names only what differs from the plain list, so
    /// the plain list's address is empty.
    /// </summary>
    public string ToUri()
    {
        var query = new QueryBuilder();

        Add(SearchParameter, Search);
        Add(StatusParameter, IsActive switch { true => ActiveStatus, false => InactiveStatus, null => null });
        Add(UnitParameter, Unit);
        Add(CurrencyParameter, Currency);
        Add(SortParameter, Sort == default && !Descending ? null : SortValue);
        Add(PageParameter, Page == 1 ? null : Page.ToString(CultureInfo.InvariantCulture));

        return query.ToString();

        void Add(string name, string? value)
        {
            if (value is not null)
            {
                query.Add(name, value);
            }
        }
    }

    public GetProductListQuery ToQuery() => new()
    {
        Search = Search,
        IsActive = IsActive,
        UnitOfMeasureCode = Unit,
        CurrencyCode = Currency,
        SortBy = Sort,
        Descending = Descending,
        Skip = (Page - 1) * PageSize,
        Take = PageSize,
    };

    /// <summary>The order as the address writes it, such as <c>-price</c> for the highest price first.</summary>
    public string SortValue => Descending ? DescendingMark + NameOf(Sort) : NameOf(Sort);

    public static (ProductSortField Field, bool Descending) ReadSort(string? sort)
    {
        var descending = sort is [DescendingMark, ..];
        var name = descending ? sort![1..] : sort;

        foreach (var known in SortNames)
        {
            if (known.Name == name)
            {
                return (known.Field, descending);
            }
        }

        return default;
    }

    private static string NameOf(ProductSortField field) => SortNames.Single(known => known.Field == field).Name;

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

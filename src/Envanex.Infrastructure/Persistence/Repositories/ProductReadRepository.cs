using System.Linq.Expressions;
using Envanex.Application.Abstractions.Persistence;
using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Domain.ValueObjects;
using Envanex.Infrastructure.Persistence.Constants;
using Microsoft.EntityFrameworkCore;

namespace Envanex.Infrastructure.Persistence.Repositories;

internal sealed class ProductReadRepository : IProductReadRepository
{
    /// <summary>The most units that the list's filter offers; it is there to choose from, not to browse.</summary>
    private const int MaxFilterUnits = 100;

    private readonly EnvanexDbContext _context;

    public ProductReadRepository(EnvanexDbContext context)
    {
        _context = context;
    }

    public IQueryable<ProductListDto> GetAll()
    {
        return _context.Products
            .AsNoTracking()
            .Join(
                _context.UnitOfMeasures,
                p => p.UnitOfMeasureId,
                u => u.Id,
                (p, u) => new ProductListDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    UnitOfMeasureName = u.Name,
                    ListPriceAmount = p.ListPrice.Amount,
                    ListPriceCurrency = p.ListPrice.Currency.Code,
                    ReorderPoint = p.ReorderPoint.Value,
                    IsActive = p.IsActive,
                });
    }

    public async Task<ProductPageDto> GetPageAsync(GetProductListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<Product> products = _context.Products.AsNoTracking();

        if (query.Search is { } search)
        {
            products = products.Where(p =>
                EF.Functions.Collate(p.Code, Collations.Search).Contains(search)
                || EF.Functions.Collate(p.Name, Collations.Search).Contains(search));
        }

        if (query.IsActive is { } isActive)
        {
            products = products.Where(p => p.IsActive == isActive);
        }

        if (query.CurrencyCode is { } currencyCode)
        {
            Currency currency = Currency.Of(currencyCode).Value;
            products = products.Where(p => p.ListPrice.Currency == currency);
        }

        // The products and their units stay entities until the last step. An order over the finished
        // rows would name members of converted values, which EF Core cannot translate (ADR 0006).
        var rows = products.Join(
            _context.UnitOfMeasures,
            p => p.UnitOfMeasureId,
            u => u.Id,
            (p, u) => new { Product = p, Unit = u });

        if (query.UnitOfMeasureCode is { } unitCode)
        {
            rows = rows.Where(r => r.Unit.Code == unitCode);
        }

        int totalCount = await rows.CountAsync(ct);

        if (totalCount <= query.Skip)
        {
            return new ProductPageDto([], totalCount);
        }

        var ordered = query.SortBy switch
        {
            ProductSortField.Code => Sort(rows, r => r.Product.Code),
            ProductSortField.Name => Sort(rows, r => r.Product.Name),
            ProductSortField.ListPrice => ThenSort(Sort(rows, r => r.Product.ListPrice.Currency), r => r.Product.ListPrice.Amount),
            ProductSortField.UnitOfMeasure => Sort(rows, r => r.Unit.Name),
            ProductSortField.ReorderPoint => Sort(rows, r => r.Product.ReorderPoint),
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.SortBy, "Unknown sort field."),
        };

        // The code is unique, so it makes every order total and every page the same on each read. It goes the
        // way of the field, so an order turned round is the same index read from its other end.
        List<ProductListDto> items = await ThenSort(ordered, r => r.Product.Code)
            .Skip(query.Skip)
            .Take(query.Take)
            .Select(r => new ProductListDto
            {
                Id = r.Product.Id,
                Code = r.Product.Code,
                Name = r.Product.Name,
                UnitOfMeasureName = r.Unit.Name,
                ListPriceAmount = r.Product.ListPrice.Amount,
                ListPriceCurrency = r.Product.ListPrice.Currency.Code,
                ReorderPoint = r.Product.ReorderPoint.Value,
                IsActive = r.Product.IsActive,
            })
            .ToListAsync(ct);

        return new ProductPageDto(items, totalCount);

        IOrderedQueryable<TRow> Sort<TRow, TKey>(IQueryable<TRow> source, Expression<Func<TRow, TKey>> key)
            => query.Descending ? source.OrderByDescending(key) : source.OrderBy(key);

        IOrderedQueryable<TRow> ThenSort<TRow, TKey>(IOrderedQueryable<TRow> source, Expression<Func<TRow, TKey>> key)
            => query.Descending ? source.ThenByDescending(key) : source.ThenBy(key);
    }

    public async Task<ProductListFiltersDto> GetFiltersAsync(CancellationToken ct = default)
    {
        List<ProductUnitDto> units = await _context.UnitOfMeasures
            .AsNoTracking()
            .Where(u => _context.Products.Any(p => p.UnitOfMeasureId == u.Id))
            .OrderBy(u => u.Name)
            .ThenBy(u => u.Code)
            .Select(u => new ProductUnitDto(u.Code, u.Name))
            .Take(MaxFilterUnits)
            .ToListAsync(ct);

        List<Currency> currencies = await _context.Products
            .AsNoTracking()
            .Select(p => p.ListPrice.Currency)
            .Distinct()
            .ToListAsync(ct);

        return new ProductListFiltersDto(units, [.. currencies.Select(c => c.Code).Order(StringComparer.Ordinal)]);
    }

    public async Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Join(
                _context.UnitOfMeasures,
                p => p.UnitOfMeasureId,
                u => u.Id,
                (p, u) => new ProductDetailDto(
                    p.Id,
                    p.Code,
                    p.Name,
                    p.UnitOfMeasureId,
                    u.Name,
                    p.ListPrice.Amount,
                    p.ListPrice.Currency.Code,
                    p.ReorderPoint.Value,
                    p.IsActive,
                    EF.Property<byte[]>(p, ColumnNames.RowVersion)))
            .FirstOrDefaultAsync(ct);
    }
}

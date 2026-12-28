using Envanex.Application.UnitOfMeasures.DTOs;

namespace Envanex.Application.Abstractions.Persistence;

public interface IUnitOfMeasureReadRepository
{
    /// <summary>The units to choose from, by name and then by code: the first thousand of them.</summary>
    Task<IReadOnlyList<UnitOfMeasureListDto>> GetAllAsync(CancellationToken ct = default);
    Task<UnitOfMeasureDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
}

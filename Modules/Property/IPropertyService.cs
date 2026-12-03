using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Property;

public interface IPropertyService
{
    Task<PagedResult<PropertyResponseDto>> GetPropertiesAsync(PropertyQueryDto query, CancellationToken ct = default);
    Task<PropertyDetailResponseDto?> GetPropertyByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<ServiceResult<PropertyDetailResponseDto>> CreatePropertyAsync(CreatePropertyDto dto, CancellationToken ct = default);
    Task<ServiceResult<PropertyDetailResponseDto>> UpdatePropertyAsync(Guid id, UpdatePropertyDto dto, CancellationToken ct = default);
    Task<ServiceResult<PropertyDetailResponseDto>> PatchPropertyAsync(Guid id, PatchPropertyDto dto, CancellationToken ct = default);
    Task<ServiceResult<PropertyResponseDto>> UpdatePropertyStatusAsync(Guid id, PropertyStatus status, CancellationToken ct = default);
    Task<ServiceResult> DeletePropertyAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<PropertyDetailResponseDto>> RestorePropertyAsync(Guid id, CancellationToken ct = default);

    Task<ServiceResult<IReadOnlyList<PropertyUnitResponseDto>>> GetPropertyUnitsAsync(Guid propertyId, CancellationToken ct = default);
    Task<ServiceResult<PropertyUnitResponseDto>> GetPropertyUnitByIdAsync(Guid propertyId, Guid unitId, CancellationToken ct = default);
    Task<ServiceResult<PropertyUnitResponseDto>> CreatePropertyUnitAsync(Guid propertyId, CreatePropertyUnitDto dto, CancellationToken ct = default);
    Task<ServiceResult<PropertyUnitResponseDto>> UpdatePropertyUnitAsync(Guid propertyId, Guid unitId, UpdatePropertyUnitDto dto, CancellationToken ct = default);
    Task<ServiceResult<PropertyUnitResponseDto>> PatchPropertyUnitAsync(Guid propertyId, Guid unitId, PatchPropertyUnitDto dto, CancellationToken ct = default);
    Task<ServiceResult<PropertyUnitResponseDto>> UpdatePropertyUnitStatusAsync(Guid propertyId, Guid unitId, UnitStatus status, CancellationToken ct = default);
    Task<ServiceResult> DeletePropertyUnitAsync(Guid propertyId, Guid unitId, bool permanent = false, CancellationToken ct = default);
}

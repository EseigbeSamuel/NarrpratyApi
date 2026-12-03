using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Common;
using NarrpratyApi.Data;

namespace NarrpratyApi.Modules.Property;

public class PropertyService(AppDbContext db) : IPropertyService
{
    public async Task<PagedResult<PropertyResponseDto>> GetPropertiesAsync(PropertyQueryDto query, CancellationToken ct = default)
    {
        IQueryable<PropertyModel> propertiesQuery = db.Properties
            .AsNoTracking()
            .Include(p => p.Units);

        if (query.IncludeDeleted)
            propertiesQuery = propertiesQuery.IgnoreQueryFilters();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            propertiesQuery = propertiesQuery.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Address.ToLower().Contains(term) ||
                p.CityStateZip.ToLower().Contains(term));
        }

        if (query.Type.HasValue)
            propertiesQuery = propertiesQuery.Where(p => p.Type == query.Type.Value);

        if (query.Status.HasValue)
            propertiesQuery = propertiesQuery.Where(p => p.Status == query.Status.Value);

        if (query.OwnerId.HasValue)
            propertiesQuery = propertiesQuery.Where(p => p.OwnerId == query.OwnerId.Value);

        propertiesQuery = ApplySorting(propertiesQuery, query.SortBy, query.SortOrder);

        var totalCount = await propertiesQuery.CountAsync(ct);

        var items = await propertiesQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        var dtos = items.Select(p => p.ToResponseDto()).ToList();
        return new PagedResult<PropertyResponseDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<PropertyDetailResponseDto?> GetPropertyByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default)
    {
        IQueryable<PropertyModel> query = db.Properties
            .AsNoTracking()
            .Include(p => p.Units);

        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        var property = await query.FirstOrDefaultAsync(p => p.Id == id, ct);
        return property?.ToDetailResponseDto();
    }

    public async Task<ServiceResult<PropertyDetailResponseDto>> CreatePropertyAsync(CreatePropertyDto dto, CancellationToken ct = default)
    {
        if (dto.OwnerId.HasValue && !await OwnerExistsAsync(dto.OwnerId.Value, ct))
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Owner '{dto.OwnerId}' does not exist.");

        var entity = dto.ToEntity();
        db.Properties.Add(entity);
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyDetailResponseDto>.Created(entity.ToDetailResponseDto());
    }

    public async Task<ServiceResult<PropertyDetailResponseDto>> UpdatePropertyAsync(Guid id, UpdatePropertyDto dto, CancellationToken ct = default)
    {
        var property = await db.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (property is null)
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Property '{id}' was not found.");

        if (dto.OwnerId.HasValue && !await OwnerExistsAsync(dto.OwnerId.Value, ct))
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Owner '{dto.OwnerId}' does not exist.");

        property.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyDetailResponseDto>.Ok(property.ToDetailResponseDto());
    }

    public async Task<ServiceResult<PropertyDetailResponseDto>> PatchPropertyAsync(Guid id, PatchPropertyDto dto, CancellationToken ct = default)
    {
        var property = await db.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (property is null)
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Property '{id}' was not found.");

        if (dto.OwnerId.HasValue && !await OwnerExistsAsync(dto.OwnerId.Value, ct))
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Owner '{dto.OwnerId}' does not exist.");

        property.ApplyPatch(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyDetailResponseDto>.Ok(property.ToDetailResponseDto());
    }

    public async Task<ServiceResult<PropertyResponseDto>> UpdatePropertyStatusAsync(Guid id, PropertyStatus status, CancellationToken ct = default)
    {
        var property = await db.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (property is null)
            return ServiceResult<PropertyResponseDto>.Fail(StatusCodes.Status404NotFound, $"Property '{id}' was not found.");

        property.Status = status;
        property.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyResponseDto>.Ok(property.ToResponseDto());
    }

    public async Task<ServiceResult> DeletePropertyAsync(Guid id, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<PropertyModel> query = db.Properties;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var property = await query.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (property is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"Property '{id}' was not found.");

        if (permanent)
        {
            db.Properties.Remove(property);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            property.IsDeleted = true;
            property.DeletedAt = now;
            property.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<PropertyDetailResponseDto>> RestorePropertyAsync(Guid id, CancellationToken ct = default)
    {
        var property = await db.Properties
            .IgnoreQueryFilters()
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (property is null)
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Property '{id}' was not found.");

        if (!property.IsDeleted)
            return ServiceResult<PropertyDetailResponseDto>.Fail(StatusCodes.Status409Conflict, $"Property '{id}' is not deleted.");

        property.IsDeleted = false;
        property.DeletedAt = null;
        property.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyDetailResponseDto>.Ok(property.ToDetailResponseDto());
    }

    public async Task<ServiceResult<IReadOnlyList<PropertyUnitResponseDto>>> GetPropertyUnitsAsync(Guid propertyId, CancellationToken ct = default)
    {
        if (!await PropertyExistsAsync(propertyId, ct))
            return ServiceResult<IReadOnlyList<PropertyUnitResponseDto>>.Fail(StatusCodes.Status404NotFound, $"Property '{propertyId}' was not found.");

        var units = await db.PropertyUnits
            .AsNoTracking()
            .Where(u => u.PropertyId == propertyId)
            .OrderBy(u => u.UnitNumber)
            .Select(u => u.ToResponseDto())
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<PropertyUnitResponseDto>>.Ok(units);
    }

    public async Task<ServiceResult<PropertyUnitResponseDto>> GetPropertyUnitByIdAsync(Guid propertyId, Guid unitId, CancellationToken ct = default)
    {
        var unit = await db.PropertyUnits
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.PropertyId == propertyId && u.Id == unitId, ct);

        return unit is not null
            ? ServiceResult<PropertyUnitResponseDto>.Ok(unit.ToResponseDto())
            : ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status404NotFound, $"Unit '{unitId}' on property '{propertyId}' was not found.");
    }

    public async Task<ServiceResult<PropertyUnitResponseDto>> CreatePropertyUnitAsync(Guid propertyId, CreatePropertyUnitDto dto, CancellationToken ct = default)
    {
        if (!await PropertyExistsAsync(propertyId, ct))
            return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status404NotFound, $"Property '{propertyId}' was not found.");

        var normalizedUnitNumber = dto.UnitNumber.Trim().ToLowerInvariant();
        var duplicateExists = await db.PropertyUnits
            .IgnoreQueryFilters()
            .AnyAsync(u => u.PropertyId == propertyId && u.UnitNumber.ToLower() == normalizedUnitNumber, ct);

        if (duplicateExists)
            return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status409Conflict, $"Unit '{dto.UnitNumber.Trim()}' already exists on property '{propertyId}'.");

        var entity = dto.ToEntity(propertyId);
        db.PropertyUnits.Add(entity);
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyUnitResponseDto>.Created(entity.ToResponseDto());
    }

    public async Task<ServiceResult<PropertyUnitResponseDto>> UpdatePropertyUnitAsync(Guid propertyId, Guid unitId, UpdatePropertyUnitDto dto, CancellationToken ct = default)
    {
        var unit = await db.PropertyUnits
            .FirstOrDefaultAsync(u => u.PropertyId == propertyId && u.Id == unitId, ct);

        if (unit is null)
            return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status404NotFound, $"Unit '{unitId}' on property '{propertyId}' was not found.");

        var normalizedUnitNumber = dto.UnitNumber.Trim().ToLowerInvariant();
        if (!string.Equals(unit.UnitNumber, dto.UnitNumber.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var duplicateExists = await db.PropertyUnits
                .IgnoreQueryFilters()
                .AnyAsync(u => u.PropertyId == propertyId && u.Id != unitId && u.UnitNumber.ToLower() == normalizedUnitNumber, ct);

            if (duplicateExists)
                return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status409Conflict, $"Unit '{dto.UnitNumber.Trim()}' already exists on property '{propertyId}'.");
        }

        unit.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyUnitResponseDto>.Ok(unit.ToResponseDto());
    }

    public async Task<ServiceResult<PropertyUnitResponseDto>> PatchPropertyUnitAsync(Guid propertyId, Guid unitId, PatchPropertyUnitDto dto, CancellationToken ct = default)
    {
        var unit = await db.PropertyUnits
            .FirstOrDefaultAsync(u => u.PropertyId == propertyId && u.Id == unitId, ct);

        if (unit is null)
            return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status404NotFound, $"Unit '{unitId}' on property '{propertyId}' was not found.");

        if (dto.UnitNumber is not null)
        {
            var normalizedUnitNumber = dto.UnitNumber.Trim().ToLowerInvariant();
            if (!string.Equals(unit.UnitNumber, dto.UnitNumber.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                var duplicateExists = await db.PropertyUnits
                    .IgnoreQueryFilters()
                    .AnyAsync(u => u.PropertyId == propertyId && u.Id != unitId && u.UnitNumber.ToLower() == normalizedUnitNumber, ct);

                if (duplicateExists)
                    return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status409Conflict, $"Unit '{dto.UnitNumber.Trim()}' already exists on property '{propertyId}'.");
            }
        }

        unit.ApplyPatch(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyUnitResponseDto>.Ok(unit.ToResponseDto());
    }

    public async Task<ServiceResult<PropertyUnitResponseDto>> UpdatePropertyUnitStatusAsync(Guid propertyId, Guid unitId, UnitStatus status, CancellationToken ct = default)
    {
        var unit = await db.PropertyUnits
            .FirstOrDefaultAsync(u => u.PropertyId == propertyId && u.Id == unitId, ct);

        if (unit is null)
            return ServiceResult<PropertyUnitResponseDto>.Fail(StatusCodes.Status404NotFound, $"Unit '{unitId}' on property '{propertyId}' was not found.");

        unit.Status = status;
        unit.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<PropertyUnitResponseDto>.Ok(unit.ToResponseDto());
    }

    public async Task<ServiceResult> DeletePropertyUnitAsync(Guid propertyId, Guid unitId, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<PropertyUnitModel> query = db.PropertyUnits;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var unit = await query.FirstOrDefaultAsync(u => u.PropertyId == propertyId && u.Id == unitId, ct);
        if (unit is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"Unit '{unitId}' on property '{propertyId}' was not found.");

        if (permanent)
        {
            db.PropertyUnits.Remove(unit);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            unit.IsDeleted = true;
            unit.DeletedAt = now;
            unit.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    private Task<bool> PropertyExistsAsync(Guid propertyId, CancellationToken ct) =>
        db.Properties.AnyAsync(p => p.Id == propertyId, ct);

    private Task<bool> OwnerExistsAsync(Guid ownerId, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Id == ownerId, ct);

    private static IQueryable<PropertyModel> ApplySorting(IQueryable<PropertyModel> query, string? sortBy, string? sortOrder)
    {
        var isAsc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "name" => isAsc ? query.OrderBy(p => p.Name) : query.OrderByDescending(p => p.Name),
            "address" => isAsc ? query.OrderBy(p => p.Address) : query.OrderByDescending(p => p.Address),
            "type" => isAsc ? query.OrderBy(p => p.Type) : query.OrderByDescending(p => p.Type),
            "status" => isAsc ? query.OrderBy(p => p.Status) : query.OrderByDescending(p => p.Status),
            "updatedat" => isAsc ? query.OrderBy(p => p.UpdatedAt) : query.OrderByDescending(p => p.UpdatedAt),
            _ => isAsc ? query.OrderBy(p => p.CreatedAt) : query.OrderByDescending(p => p.CreatedAt)
        };
    }
}

using Mapster;

namespace NarrpratyApi.Modules.Property;

public static class PropertyMapper
{
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        config.NewConfig<PropertyUnitModel, PropertyUnitResponseDto>();

        config.NewConfig<CreatePropertyDto, PropertyModel>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Status)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Owner)
            .Ignore(dest => dest.Units)
            .Map(dest => dest.Name, src => src.Name.Trim())
            .Map(dest => dest.Address, src => src.Address.Trim())
            .Map(dest => dest.CityStateZip, src => src.CityStateZip.Trim())
            .Map(dest => dest.Notes, src => string.IsNullOrWhiteSpace(src.Notes) ? null : src.Notes.Trim());

        config.NewConfig<CreatePropertyUnitDto, PropertyUnitModel>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.PropertyId)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Property)
            .Map(dest => dest.UnitNumber, src => src.UnitNumber.Trim());
    }

    public static PropertyResponseDto ToResponseDto(this PropertyModel property)
    {
        var activeUnits = property.Units.Where(u => !u.IsDeleted).ToList();
        return new PropertyResponseDto(
            property.Id,
            property.OwnerId,
            property.Name,
            property.Address,
            property.CityStateZip,
            property.Type,
            property.Status,
            property.Notes,
            activeUnits.Count,
            activeUnits.Count(u => u.Status == UnitStatus.Occupied),
            activeUnits.Count(u => u.Status == UnitStatus.Vacant),
            activeUnits.Sum(u => u.MonthlyRent),
            property.CreatedAt,
            property.UpdatedAt
        );
    }

    public static PropertyDetailResponseDto ToDetailResponseDto(this PropertyModel property) =>
        new(
            property.Id,
            property.OwnerId,
            property.Name,
            property.Address,
            property.CityStateZip,
            property.Type,
            property.Status,
            property.Notes,
            property.Units.Where(u => !u.IsDeleted).OrderBy(u => u.UnitNumber).Select(u => u.ToResponseDto()).ToList(),
            property.CreatedAt,
            property.UpdatedAt
        );

    public static PropertyUnitResponseDto ToResponseDto(this PropertyUnitModel unit) =>
        unit.Adapt<PropertyUnitResponseDto>();

    public static PropertyModel ToEntity(this CreatePropertyDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<PropertyModel>();
        entity.Id = Guid.NewGuid();
        entity.Status = PropertyStatus.Active;
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static PropertyUnitModel ToEntity(this CreatePropertyUnitDto dto, Guid propertyId)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<PropertyUnitModel>();
        entity.Id = Guid.NewGuid();
        entity.PropertyId = propertyId;
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static void ApplyUpdate(this PropertyModel property, UpdatePropertyDto dto)
    {
        property.Name = dto.Name.Trim();
        property.Address = dto.Address.Trim();
        property.CityStateZip = dto.CityStateZip.Trim();
        property.Type = dto.Type;
        property.Status = dto.Status;
        property.OwnerId = dto.OwnerId;
        property.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        property.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyPatch(this PropertyModel property, PatchPropertyDto dto)
    {
        if (dto.Name is not null)
            property.Name = dto.Name.Trim();

        if (dto.Address is not null)
            property.Address = dto.Address.Trim();

        if (dto.CityStateZip is not null)
            property.CityStateZip = dto.CityStateZip.Trim();

        if (dto.Type.HasValue)
            property.Type = dto.Type.Value;

        if (dto.Status.HasValue)
            property.Status = dto.Status.Value;

        if (dto.OwnerId.HasValue)
            property.OwnerId = dto.OwnerId.Value;

        if (dto.Notes is not null)
            property.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        property.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyUpdate(this PropertyUnitModel unit, UpdatePropertyUnitDto dto)
    {
        unit.UnitNumber = dto.UnitNumber.Trim();
        unit.Bedrooms = dto.Bedrooms;
        unit.Bathrooms = dto.Bathrooms;
        unit.SquareFeet = dto.SquareFeet;
        unit.MonthlyRent = dto.MonthlyRent;
        unit.Status = dto.Status;
        unit.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyPatch(this PropertyUnitModel unit, PatchPropertyUnitDto dto)
    {
        if (dto.UnitNumber is not null)
            unit.UnitNumber = dto.UnitNumber.Trim();

        if (dto.Bedrooms.HasValue)
            unit.Bedrooms = dto.Bedrooms.Value;

        if (dto.Bathrooms.HasValue)
            unit.Bathrooms = dto.Bathrooms.Value;

        if (dto.SquareFeet.HasValue)
            unit.SquareFeet = dto.SquareFeet.Value;

        if (dto.MonthlyRent.HasValue)
            unit.MonthlyRent = dto.MonthlyRent.Value;

        if (dto.Status.HasValue)
            unit.Status = dto.Status.Value;

        unit.UpdatedAt = DateTimeOffset.UtcNow;
    }
}

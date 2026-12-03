namespace NarrpratyApi.Modules.Property;

public record PropertyUnitResponseDto(
    Guid Id,
    Guid PropertyId,
    string UnitNumber,
    int Bedrooms,
    double Bathrooms,
    int SquareFeet,
    decimal MonthlyRent,
    UnitStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record PropertyResponseDto(
    Guid Id,
    Guid? OwnerId,
    string Name,
    string Address,
    string CityStateZip,
    PropertyType Type,
    PropertyStatus Status,
    string? Notes,
    int UnitCount,
    int OccupiedUnits,
    int VacantUnits,
    decimal TotalMonthlyRent,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record PropertyDetailResponseDto(
    Guid Id,
    Guid? OwnerId,
    string Name,
    string Address,
    string CityStateZip,
    PropertyType Type,
    PropertyStatus Status,
    string? Notes,
    IReadOnlyList<PropertyUnitResponseDto> Units,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record CreatePropertyDto(
    string Name,
    string Address,
    string CityStateZip,
    PropertyType Type = PropertyType.MultiFamily,
    Guid? OwnerId = null,
    string? Notes = null
);

public record UpdatePropertyDto(
    string Name,
    string Address,
    string CityStateZip,
    PropertyType Type,
    PropertyStatus Status,
    Guid? OwnerId,
    string? Notes
);

public record PatchPropertyDto(
    string? Name = null,
    string? Address = null,
    string? CityStateZip = null,
    PropertyType? Type = null,
    PropertyStatus? Status = null,
    Guid? OwnerId = null,
    string? Notes = null
);

public record UpdatePropertyStatusDto(PropertyStatus Status);

public record CreatePropertyUnitDto(
    string UnitNumber,
    int Bedrooms,
    double Bathrooms,
    int SquareFeet,
    decimal MonthlyRent,
    UnitStatus Status = UnitStatus.Vacant
);

public record UpdatePropertyUnitDto(
    string UnitNumber,
    int Bedrooms,
    double Bathrooms,
    int SquareFeet,
    decimal MonthlyRent,
    UnitStatus Status
);

public record PatchPropertyUnitDto(
    string? UnitNumber = null,
    int? Bedrooms = null,
    double? Bathrooms = null,
    int? SquareFeet = null,
    decimal? MonthlyRent = null,
    UnitStatus? Status = null
);

public record UpdateUnitStatusDto(UnitStatus Status);

public record PropertyQueryDto(
    string? Search = null,
    PropertyType? Type = null,
    PropertyStatus? Status = null,
    Guid? OwnerId = null,
    bool IncludeDeleted = false,
    string? SortBy = "createdAt",
    string? SortOrder = "desc",
    int Page = 1,
    int PageSize = 20
);

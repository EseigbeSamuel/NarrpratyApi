using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Modules.Property;

public class PropertyModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string CityStateZip { get; set; } = string.Empty;
    public PropertyType Type { get; set; } = PropertyType.MultiFamily;
    public PropertyStatus Status { get; set; } = PropertyStatus.Active;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public UserModal? Owner { get; set; }
    public ICollection<PropertyUnitModel> Units { get; set; } = [];
}

public class PropertyUnitModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PropertyId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public int Bedrooms { get; set; }
    public double Bathrooms { get; set; }
    public int SquareFeet { get; set; }
    public decimal MonthlyRent { get; set; }
    public UnitStatus Status { get; set; } = UnitStatus.Vacant;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public PropertyModel Property { get; set; } = null!;
}

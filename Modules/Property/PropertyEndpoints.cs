using Microsoft.AspNetCore.Mvc;
using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Property;

public static class PropertyEndpoints
{
    public static IEndpointRouteBuilder MapPropertyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/properties")
            .WithTags("Properties");

        group.MapGet("/", GetPropertiesAsync)
            .WithName("GetProperties")
            .WithSummary("Get paginated list of properties with filtering and sorting")
            .Produces<PagedResult<PropertyResponseDto>>()
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetPropertyByIdAsync)
            .WithName("GetPropertyById")
            .WithSummary("Get a property with its units by ID")
            .Produces<PropertyDetailResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreatePropertyAsync)
            .WithName("CreateProperty")
            .WithSummary("Create a new property")
            .Produces<PropertyDetailResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{id:guid}", UpdatePropertyAsync)
            .WithName("UpdateProperty")
            .WithSummary("Fully update an existing property")
            .Produces<PropertyDetailResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}", PatchPropertyAsync)
            .WithName("PatchProperty")
            .WithSummary("Partially update an existing property")
            .Produces<PropertyDetailResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/status", UpdatePropertyStatusAsync)
            .WithName("UpdatePropertyStatus")
            .WithSummary("Update a property's status")
            .Produces<PropertyResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeletePropertyAsync)
            .WithName("DeleteProperty")
            .WithSummary("Soft-delete a property, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/restore", RestorePropertyAsync)
            .WithName("RestoreProperty")
            .WithSummary("Restore a soft-deleted property")
            .Produces<PropertyDetailResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // Nested Unit Endpoints
        var unitsGroup = group.MapGroup("/{propertyId:guid}/units")
            .WithTags("Property Units");

        unitsGroup.MapGet("/", GetUnitsAsync)
            .WithName("GetPropertyUnits")
            .WithSummary("Get all units for a property")
            .Produces<IReadOnlyList<PropertyUnitResponseDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        unitsGroup.MapGet("/{unitId:guid}", GetUnitByIdAsync)
            .WithName("GetPropertyUnitById")
            .WithSummary("Get a single unit for a property")
            .Produces<PropertyUnitResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        unitsGroup.MapPost("/", CreateUnitAsync)
            .WithName("CreatePropertyUnit")
            .WithSummary("Add a new unit to a property")
            .Produces<PropertyUnitResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        unitsGroup.MapPut("/{unitId:guid}", UpdateUnitAsync)
            .WithName("UpdatePropertyUnit")
            .WithSummary("Fully update a unit on a property")
            .Produces<PropertyUnitResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        unitsGroup.MapPatch("/{unitId:guid}", PatchUnitAsync)
            .WithName("PatchPropertyUnit")
            .WithSummary("Partially update a unit on a property")
            .Produces<PropertyUnitResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        unitsGroup.MapPatch("/{unitId:guid}/status", UpdateUnitStatusAsync)
            .WithName("UpdatePropertyUnitStatus")
            .WithSummary("Update a unit's occupancy/maintenance status")
            .Produces<PropertyUnitResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        unitsGroup.MapDelete("/{unitId:guid}", DeleteUnitAsync)
            .WithName("DeletePropertyUnit")
            .WithSummary("Soft-delete a unit, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GetPropertiesAsync(
        [AsParameters] PropertyQueryDto query,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidateQuery(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.GetPropertiesAsync(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetPropertyByIdAsync(
        Guid id,
        [FromQuery] bool includeDeleted,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var property = await propertyService.GetPropertyByIdAsync(id, includeDeleted, ct);
        return property is not null
            ? Results.Ok(property)
            : Results.Problem(detail: $"Property '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreatePropertyAsync(
        CreatePropertyDto dto,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.CreatePropertyAsync(dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetPropertyById", new { id = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdatePropertyAsync(
        Guid id,
        UpdatePropertyDto dto,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.UpdatePropertyAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> PatchPropertyAsync(
        Guid id,
        PatchPropertyDto dto,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePatch(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.PatchPropertyAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdatePropertyStatusAsync(
        Guid id,
        UpdatePropertyStatusDto dto,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(dto.Status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Status"] = ["Invalid property status."]
            });
        }

        var result = await propertyService.UpdatePropertyStatusAsync(id, dto.Status, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeletePropertyAsync(
        Guid id,
        [FromQuery] bool permanent,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var result = await propertyService.DeletePropertyAsync(id, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RestorePropertyAsync(
        Guid id,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var result = await propertyService.RestorePropertyAsync(id, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetUnitsAsync(
        Guid propertyId,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var result = await propertyService.GetPropertyUnitsAsync(propertyId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetUnitByIdAsync(
        Guid propertyId,
        Guid unitId,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var result = await propertyService.GetPropertyUnitByIdAsync(propertyId, unitId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> CreateUnitAsync(
        Guid propertyId,
        CreatePropertyUnitDto dto,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreateUnit(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.CreatePropertyUnitAsync(propertyId, dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetPropertyUnitById", new { propertyId, unitId = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateUnitAsync(
        Guid propertyId,
        Guid unitId,
        UpdatePropertyUnitDto dto,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdateUnit(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.UpdatePropertyUnitAsync(propertyId, unitId, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> PatchUnitAsync(
        Guid propertyId,
        Guid unitId,
        PatchPropertyUnitDto dto,
        PropertyValidator validator,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePatchUnit(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await propertyService.PatchPropertyUnitAsync(propertyId, unitId, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateUnitStatusAsync(
        Guid propertyId,
        Guid unitId,
        UpdateUnitStatusDto dto,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(dto.Status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Status"] = ["Invalid unit status."]
            });
        }

        var result = await propertyService.UpdatePropertyUnitStatusAsync(propertyId, unitId, dto.Status, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeleteUnitAsync(
        Guid propertyId,
        Guid unitId,
        [FromQuery] bool permanent,
        IPropertyService propertyService,
        CancellationToken ct)
    {
        var result = await propertyService.DeletePropertyUnitAsync(propertyId, unitId, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static IResult ToProblemResult(int statusCode, string? error) =>
        Results.Problem(detail: error ?? "An error occurred.", statusCode: statusCode);
}

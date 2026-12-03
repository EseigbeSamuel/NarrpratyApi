using Microsoft.AspNetCore.Mvc;
using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.User;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
            .WithTags("Users");

        group.MapGet("/", GetUsersAsync)
            .WithName("GetUsers")
            .WithSummary("Get paginated list of users with filtering and sorting")
            .Produces<PagedResult<UserResponseDto>>()
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetUserByIdAsync)
            .WithName("GetUserById")
            .WithSummary("Get a single user by ID")
            .Produces<UserResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-email/{email}", GetUserByEmailAsync)
            .WithName("GetUserByEmail")
            .WithSummary("Get a single user by email address")
            .Produces<UserResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateUserAsync)
            .WithName("CreateUser")
            .WithSummary("Create a new user")
            .Produces<UserResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateUserAsync)
            .WithName("UpdateUser")
            .WithSummary("Fully update an existing user")
            .Produces<UserResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id:guid}", PatchUserAsync)
            .WithName("PatchUser")
            .WithSummary("Partially update an existing user")
            .Produces<UserResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id:guid}/status", UpdateUserStatusAsync)
            .WithName("UpdateUserStatus")
            .WithSummary("Update a user's account status")
            .Produces<UserResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/change-password", ChangePasswordAsync)
            .WithName("ChangeUserPassword")
            .WithSummary("Change a user's password")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteUserAsync)
            .WithName("DeleteUser")
            .WithSummary("Soft-delete a user, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/restore", RestoreUserAsync)
            .WithName("RestoreUser")
            .WithSummary("Restore a soft-deleted user")
            .Produces<UserResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetUsersAsync(
        [AsParameters] UserQueryDto query,
        UserValidator validator,
        IUserService userService,
        CancellationToken ct)
    {
        var errors = validator.ValidateQuery(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await userService.GetUsersAsync(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetUserByIdAsync(
        Guid id,
        [FromQuery] bool includeDeleted,
        IUserService userService,
        CancellationToken ct)
    {
        var user = await userService.GetUserByIdAsync(id, includeDeleted, ct);
        return user is not null
            ? Results.Ok(user)
            : Results.Problem(detail: $"User '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetUserByEmailAsync(
        string email,
        IUserService userService,
        CancellationToken ct)
    {
        var user = await userService.GetUserByEmailAsync(email, ct);
        return user is not null
            ? Results.Ok(user)
            : Results.Problem(detail: $"User with email '{email}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreateUserAsync(
        CreateUserDto dto,
        UserValidator validator,
        IUserService userService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await userService.CreateUserAsync(dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetUserById", new { id = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateUserAsync(
        Guid id,
        UpdateUserDto dto,
        UserValidator validator,
        IUserService userService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await userService.UpdateUserAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> PatchUserAsync(
        Guid id,
        PatchUserDto dto,
        UserValidator validator,
        IUserService userService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePatch(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await userService.PatchUserAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateUserStatusAsync(
        Guid id,
        UpdateUserStatusDto dto,
        IUserService userService,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(dto.Status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Status"] = ["Invalid user status."]
            });
        }

        var result = await userService.UpdateUserStatusAsync(id, dto.Status, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> ChangePasswordAsync(
        Guid id,
        ChangePasswordDto dto,
        UserValidator validator,
        IUserService userService,
        CancellationToken ct)
    {
        var errors = validator.ValidateChangePassword(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await userService.ChangeUserPasswordAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeleteUserAsync(
        Guid id,
        [FromQuery] bool permanent,
        IUserService userService,
        CancellationToken ct)
    {
        var result = await userService.DeleteUserAsync(id, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RestoreUserAsync(
        Guid id,
        IUserService userService,
        CancellationToken ct)
    {
        var result = await userService.RestoreUserAsync(id, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static IResult ToProblemResult(int statusCode, string? error) =>
        Results.Problem(detail: error ?? "An error occurred.", statusCode: statusCode);
}

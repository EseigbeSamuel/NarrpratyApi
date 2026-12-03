namespace NarrpratyApi.Common;

public record ServiceResult(bool IsSuccess, int StatusCode, string? Error = null)
{
    public static ServiceResult Ok() => new(true, StatusCodes.Status200OK);
    public static ServiceResult NoContent() => new(true, StatusCodes.Status204NoContent);
    public static ServiceResult Fail(int statusCode, string error) => new(false, statusCode, error);
}

public record ServiceResult<T>(bool IsSuccess, int StatusCode, T? Data = default, string? Error = null)
{
    public static ServiceResult<T> Ok(T data) => new(true, StatusCodes.Status200OK, data);
    public static ServiceResult<T> Created(T data) => new(true, StatusCodes.Status201Created, data);
    public static ServiceResult<T> Fail(int statusCode, string error) => new(false, statusCode, default, error);
}

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

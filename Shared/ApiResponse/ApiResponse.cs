namespace Shared.Responses;

public static class ApiResponse
{
    public static DataResponse<T> Success<T>(T data, string message = "Thành công", int statusCode = 200, string? traceId = null) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Success = true,
            Data = data,
            TraceId = traceId,
        };

    public static ErrorResponse Error(
        string message, int statusCode = 400, string? error = null, List<string>? errors = null, string? traceId = null) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Success = false,
            Error = error,
            Errors = errors,
            TraceId = traceId,
        };

    public static PaginatedResponse<T> Paginated<T>(
        List<T> data, int page, int pageSize, int totalItems, string message = "Thành công", string? traceId = null)
    {
        var totalPages = pageSize > 0 ? (int)Math.Ceiling(totalItems / (double)pageSize) : 0;

        return new PaginatedResponse<T>
        {
            StatusCode = 200,
            Message = message,
            Success = true,
            Data = data,
            TraceId = traceId,
            Pagination = new PaginationMeta
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages,
                HasNext = page < totalPages,
                HasPrev = page > 1,
            },
        };
    }
}
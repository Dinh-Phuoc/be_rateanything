namespace Shared.Responses;

public static class ApiResponse
{
    public static ReadResponse<T> Success<T>(T data, string message = "Thành công", int statusCode = 200) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Success = true,
            Data = data
        };

    public static BaseResponse Success(string message = "Thành công") =>
        new()
        {
            StatusCode = 200,
            Message = message,
            Success = true
        };

    public static BaseResponse Error(
        string message, int statusCode = 400, string? error = null, List<string>? errors = null) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Success = false,
            Error = error,
            Errors = errors
        };

    public static PaginatedResponse<T> Paginated<T>(
        List<T> data, int page, int pageSize, int totalItems, string message = "Thành công")
    {
        var totalPages = pageSize > 0 ? (int)Math.Ceiling(totalItems / (double)pageSize) : 0;

        return new PaginatedResponse<T>
        {
            StatusCode = 200,
            Message = message,
            Success = true,
            Data = data,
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

    public static BaseResponse NotFound(string message = "Không tìm thấy dữ liệu") =>
        new()
        {
            StatusCode = 404,
            Message = message,
            Success = false
        };

    public static BaseResponse Unauthorized(string message = "Bạn không có quyền truy cập") =>
        new()
        {
            StatusCode = 401,
            Message = message,
            Success = false
        };

    public static BaseResponse Forbidden(string message = "Bạn không có quyền truy cập") =>
        new()
        {
            StatusCode = 403,
            Message = message,
            Success = false
        };
}